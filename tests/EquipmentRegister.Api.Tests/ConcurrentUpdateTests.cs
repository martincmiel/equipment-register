using System.Net;
using System.Net.Http.Json;
using EquipmentRegister.Application.Dtos;

namespace EquipmentRegister.Api.Tests;

public sealed class ConcurrentUpdateTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Of_100_parallel_updates_of_one_version_exactly_one_succeeds()
    {
        var client = factory.CreateClient();
        const string url = "/api/equipment/a1b2c3d4-0000-4000-8000-000000000003";
        var stored = (await client.GetFromJsonAsync<EquipmentResponse>(url))!;
        var request = new UpdateEquipmentRequest
        {
            InventoryNumber = stored.InventoryNumber,
            Name = stored.Name,
            CategoryId = stored.CategoryId,
            Status = stored.Status,
            PurchaseDate = stored.PurchaseDate,
            PurchasePrice = stored.PurchasePrice,
            WarrantyUntil = stored.WarrantyUntil,
            Note = stored.Note,
            Version = stored.Version,
        };

        var responses = await Task.WhenAll(
            Enumerable.Range(1, 100).Select(number => client.PutAsJsonAsync(url, request with { Name = $"Název {number}" })));

        Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.OK));
        Assert.Equal(99, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));

        var saved = (await client.GetFromJsonAsync<EquipmentResponse>(url))!;
        var winner = await responses.Single(response => response.StatusCode == HttpStatusCode.OK)
            .Content.ReadFromJsonAsync<EquipmentResponse>();
        Assert.Equal(winner, saved);
        Assert.Equal(stored.Version + 1, saved.Version);
    }
}
