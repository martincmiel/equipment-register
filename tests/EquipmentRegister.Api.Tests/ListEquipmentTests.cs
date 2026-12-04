using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using EquipmentRegister.Application.Dtos;
using EquipmentRegister.Application.Entities;

namespace EquipmentRegister.Api.Tests;

public sealed class ListEquipmentTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string MonitorCategoryId = "6f1f6d0c-1b1e-4c55-9a0a-000000000002";

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task First_page_has_10_active_records_sorted_by_inventory_number()
    {
        var page = await GetPage("");

        Assert.Equal(1, page.Page);
        Assert.Equal(10, page.PageSize);
        Assert.Equal(37, page.TotalCount);
        Assert.Equal(
            Enumerable.Range(1, 10).Select(number => $"INV-{number:0000}"),
            page.Items.Select(item => item.InventoryNumber));
    }

    [Fact]
    public async Task Cancelled_records_are_listed_only_when_asked_for()
    {
        var active = await GetAllItems("");
        var all = await GetAllItems("includeCancelled=true");

        Assert.Equal(37, active.Count);
        Assert.DoesNotContain(active, item => item.IsDeleted);
        Assert.Equal(40, all.Count);
        Assert.Equal(["INV-0035", "INV-0036", "INV-0900"], all.Where(item => item.IsDeleted).Select(item => item.InventoryNumber));
    }

    [Fact]
    public async Task Row_carries_the_category_name_and_the_assignee()
    {
        var assigned = Assert.Single((await GetPage("search=INV-0001")).Items);
        var inStock = Assert.Single((await GetPage("search=INV-0003")).Items);

        Assert.Equal("Notebook", assigned.CategoryName);
        Assert.Equal(EquipmentStatus.Assigned, assigned.Status);
        Assert.Equal("Jana Nováková", assigned.AssignedTo);
        Assert.Equal(1, assigned.Version);
        Assert.Null(inStock.AssignedTo);
    }

    [Theory]
    [InlineData("ctecka")]
    [InlineData("ČTEČKA")]
    [InlineData("inv-0019")]
    public async Task Search_ignores_case_and_diacritics_in_the_name_and_the_inventory_number(string search)
    {
        var page = await GetPage($"search={Uri.EscapeDataString(search)}");

        Assert.Equal("INV-0019", Assert.Single(page.Items).InventoryNumber);
    }

    [Fact]
    public async Task Sorting_by_name_follows_the_Czech_alphabet()
    {
        var names = (await GetAllItems("sortBy=name")).Select(item => item.Name).ToList();
        var nameSequence = string.Join(" | ", names);

        Assert.Contains("Apple Magic Keyboard | Čtečka čárových kódů Zebra DS2208 | Dell Latitude 7450", nameSequence);
        Assert.Contains("HP EliteBook 840 G11 | Huawei MatePad 11 | Chytré hodinky Garmin Venu 3 | iPad Air 11\"", nameSequence);
        Assert.Contains("Samsung ViewFinity S8 | Šroubovací zámek Kensington | Tablet se zárukou již prošlou", nameSequence);
        Assert.Equal("Žehlička na kabely (organizér)", names[^1]);
    }

    [Theory]
    [InlineData("asc")]
    [InlineData("desc")]
    public async Task Equal_names_are_ordered_by_inventory_number_whatever_the_file_order(string direction)
    {
        await using var reversedFactory = new ApiFactory();
        MoveRecordToEndOfFile(reversedFactory, "INV-0005");

        var items = await GetAllItems(reversedFactory.CreateClient(), $"sortBy=name&sortDirection={direction}");

        Assert.Equal(
            ["INV-0005", "INV-0006"],
            items.Where(item => item.Name == "Dell U2724D").Select(item => item.InventoryNumber));
    }

    [Fact]
    public async Task Sorting_by_status_follows_the_declared_order()
    {
        var statuses = (await GetAllItems("sortBy=status")).Select(item => item.Status).ToList();

        Assert.Equal(statuses.Order(), statuses);
        Assert.Equal(
            [EquipmentStatus.InStock, EquipmentStatus.Assigned, EquipmentStatus.InRepair, EquipmentStatus.Retired],
            statuses.Distinct());
    }

    [Theory]
    [InlineData("inventoryNumber", "INV-0040")]
    [InlineData("name", "INV-0023")]
    [InlineData("status", "INV-0011")]
    public async Task Descending_sort_starts_with_the_last_value_of_the_column(string sortBy, string expectedFirst)
    {
        var page = await GetPage($"sortBy={sortBy}&sortDirection=desc");

        Assert.Equal(expectedFirst, page.Items[0].InventoryNumber);
    }

    [Fact]
    public async Task Category_and_status_filters_combine()
    {
        var items = await GetAllItems($"categoryId={MonitorCategoryId}&status=InStock");

        Assert.Equal(["INV-0006", "INV-0024", "INV-0033"], items.Select(item => item.InventoryNumber));
    }

    [Fact]
    public async Task Last_page_holds_the_remainder()
    {
        var page = await GetPage("page=4");

        Assert.Equal(7, page.Items.Count);
        Assert.Equal("INV-0040", page.Items[^1].InventoryNumber);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(int.MaxValue)]
    public async Task Page_past_the_last_one_is_empty_with_the_real_total(int pageNumber)
    {
        var page = await GetPage($"page={pageNumber}");

        Assert.Empty(page.Items);
        Assert.Equal(pageNumber, page.Page);
        Assert.Equal(37, page.TotalCount);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("sortBy=price")]
    [InlineData("sortDirection=up")]
    [InlineData("status=Lost")]
    [InlineData("status=99")]
    [InlineData("status=Assigned,InRepair")]
    [InlineData("status=0")]
    [InlineData("categoryId=not-a-guid")]
    public async Task Invalid_query_is_a_validation_problem(string query)
    {
        var response = await _client.GetAsync($"/api/equipment?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    private Task<PagedResult<EquipmentListItemResponse>> GetPage(string query) => GetPage(_client, query);

    private Task<List<EquipmentListItemResponse>> GetAllItems(string query) => GetAllItems(_client, query);

    private static async Task<PagedResult<EquipmentListItemResponse>> GetPage(HttpClient client, string query)
    {
        var page = await client.GetFromJsonAsync<PagedResult<EquipmentListItemResponse>>($"/api/equipment?{query}");

        Assert.NotNull(page);
        return page;
    }

    private static async Task<List<EquipmentListItemResponse>> GetAllItems(HttpClient client, string query)
    {
        var items = new List<EquipmentListItemResponse>();

        for (var pageNumber = 1; ; pageNumber++)
        {
            var page = await GetPage(client, $"{query}&page={pageNumber}");
            items.AddRange(page.Items);

            if (page.Items.Count == 0 || items.Count >= page.TotalCount)
            {
                return items;
            }
        }
    }

    private static void MoveRecordToEndOfFile(ApiFactory factory, string inventoryNumber)
    {
        var filePath = Path.Combine(factory.DataDirectory, "equipment.json");
        var records = JsonNode.Parse(File.ReadAllText(filePath))!.AsArray();
        var record = records.Single(node => (string?)node!["inventoryNumber"] == inventoryNumber);

        records.Remove(record);
        records.Add(record);
        File.WriteAllText(filePath, records.ToJsonString());
    }
}
