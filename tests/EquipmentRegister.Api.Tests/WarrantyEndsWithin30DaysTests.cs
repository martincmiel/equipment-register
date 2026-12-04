using System.Net;
using System.Net.Http.Json;
using EquipmentRegister.Application.Dtos;
using EquipmentRegister.Application.Entities;

namespace EquipmentRegister.Api.Tests;

// Each test creates a record of its own, so the tests don't depend on their order.
public sealed class WarrantyEndsWithin30DaysTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly Guid NotebookCategoryId = Guid.Parse("6f1f6d0c-1b1e-4c55-9a0a-000000000001");
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Now);
    private static int _lastInventoryNumber = 2000;

    private readonly HttpClient _client = factory.CreateClient();

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(30, true)]
    [InlineData(31, false)]
    public async Task Warranty_ending_between_today_and_30_days_from_today_is_flagged(
        int warrantyDaysFromToday,
        bool expectedFlag)
    {
        var warrantyUntil = Today.AddDays(warrantyDaysFromToday);
        var created = await CreateEquipment(warrantyUntil);

        var item = await GetListItem(created.InventoryNumber);

        Assert.Equal(warrantyUntil, item.WarrantyUntil);
        Assert.Equal(expectedFlag, item.WarrantyEndsWithin30Days);
    }

    [Fact]
    public async Task Equipment_without_a_warranty_is_not_flagged()
    {
        var created = await CreateEquipment(warrantyUntil: null);

        var item = await GetListItem(created.InventoryNumber);

        Assert.Null(item.WarrantyUntil);
        Assert.False(item.WarrantyEndsWithin30Days);
    }

    [Fact]
    public async Task Cancelled_equipment_is_not_flagged_even_when_its_warranty_ends_soon()
    {
        var created = await CreateEquipment(Today.AddDays(5));
        var cancelResponse = await _client.PostAsJsonAsync(
            $"/api/equipment/{created.Id}/cancel",
            new CancelOrRestoreEquipmentRequest { Version = created.Version });
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);

        var item = await GetListItem(created.InventoryNumber);

        Assert.True(item.IsDeleted);
        Assert.False(item.WarrantyEndsWithin30Days);
    }

    private async Task<EquipmentResponse> CreateEquipment(DateOnly? warrantyUntil)
    {
        var response = await _client.PostAsJsonAsync("/api/equipment", new EquipmentRequest
        {
            InventoryNumber = $"INV-{Interlocked.Increment(ref _lastInventoryNumber):0000}",
            Name = "Dell Latitude 7450",
            CategoryId = NotebookCategoryId,
            Status = EquipmentStatus.InStock,
            PurchaseDate = Today.AddDays(-60),
            PurchasePrice = 25990m,
            WarrantyUntil = warrantyUntil,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<EquipmentResponse>();
        Assert.NotNull(created);
        return created;
    }

    private async Task<EquipmentListItemResponse> GetListItem(string inventoryNumber)
    {
        var page = await _client.GetFromJsonAsync<PagedResult<EquipmentListItemResponse>>(
            $"/api/equipment?search={inventoryNumber}&includeCancelled=true");
        Assert.NotNull(page);

        return Assert.Single(page.Items);
    }
}
