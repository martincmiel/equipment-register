using System.Net;
using System.Net.Http.Json;
using EquipmentRegister.Application.Dtos;
using EquipmentRegister.Application.Entities;
using Microsoft.AspNetCore.Mvc;

namespace EquipmentRegister.Api.Tests;

public sealed class GetEquipmentByIdTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Equipment_comes_back_with_every_field()
    {
        var equipment = await _client.GetFromJsonAsync<EquipmentResponse>(
            "/api/equipment/a1b2c3d4-0000-4000-8000-000000000001");

        Assert.Equal(
            new EquipmentResponse
            {
                Id = Guid.Parse("a1b2c3d4-0000-4000-8000-000000000001"),
                InventoryNumber = "INV-0001",
                Name = "Lenovo ThinkPad T14 Gen 5",
                CategoryId = Guid.Parse("6f1f6d0c-1b1e-4c55-9a0a-000000000001"),
                Status = EquipmentStatus.Assigned,
                AssignedTo = "Jana Nováková",
                AssignedDate = new DateOnly(2025, 10, 19),
                PurchaseDate = new DateOnly(2025, 10, 9),
                PurchasePrice = 32990m,
                WarrantyUntil = new DateOnly(2028, 10, 9),
                Note = "Včetně originální nabíječky a brašny.",
                IsDeleted = false,
                DeletedAt = null,
                Version = 1,
                UpdatedAt = new DateTimeOffset(2026, 12, 3, 8, 0, 0, TimeSpan.Zero),
            },
            equipment);
    }

    [Fact]
    public async Task Cancelled_equipment_is_still_returned()
    {
        var equipment = await _client.GetFromJsonAsync<EquipmentResponse>(
            "/api/equipment/a1b2c3d4-0000-4000-8000-000000000036");

        Assert.NotNull(equipment);
        Assert.Equal("INV-0036", equipment.InventoryNumber);
        Assert.True(equipment.IsDeleted);
        Assert.Equal(new DateTimeOffset(2026, 11, 28, 8, 0, 0, TimeSpan.Zero), equipment.DeletedAt);
    }

    [Fact]
    public async Task Unknown_id_is_a_not_found_problem_naming_the_id()
    {
        var id = Guid.NewGuid();

        var response = await _client.GetAsync($"/api/equipment/{id}");
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.NotNull(problem);
        Assert.Equal($"Záznam s id {id} neexistuje.", problem.Detail);
    }

    [Fact]
    public async Task Id_that_is_not_a_guid_is_not_found()
    {
        var response = await _client.GetAsync("/api/equipment/INV-0001");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
