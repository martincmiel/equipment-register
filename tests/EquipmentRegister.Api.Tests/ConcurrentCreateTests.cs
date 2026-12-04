using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using EquipmentRegister.Application.Dtos;
using EquipmentRegister.Application.Entities;

namespace EquipmentRegister.Api.Tests;

public sealed class ConcurrentCreateTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Of_100_parallel_creates_of_one_inventory_number_exactly_one_succeeds()
    {
        var client = factory.CreateClient();
        var request = new EquipmentRequest
        {
            InventoryNumber = "INV-0100",
            Name = "Dell Latitude 7450",
            CategoryId = Guid.Parse("6f1f6d0c-1b1e-4c55-9a0a-000000000001"),
            Status = EquipmentStatus.InStock,
            PurchaseDate = DateOnly.FromDateTime(DateTime.Now).AddDays(-30),
            PurchasePrice = 25990m,
        };

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 100).Select(_ => client.PostAsJsonAsync("/api/equipment", request)));

        Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.Created));
        Assert.Equal(99, responses.Count(response => response.StatusCode == HttpStatusCode.BadRequest));

        var savedFile = await File.ReadAllTextAsync(Path.Combine(factory.DataDirectory, "equipment.json"));
        Assert.Single(
            JsonNode.Parse(savedFile)!.AsArray(),
            record => (string?)record!["inventoryNumber"] == "INV-0100");
    }
}
