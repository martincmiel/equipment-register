using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EquipmentRegister.Application.Dtos;
using EquipmentRegister.Application.Entities;
using Microsoft.AspNetCore.Mvc;

namespace EquipmentRegister.Api.Tests;

// Each test changes a record of its own, so the tests don't depend on their order.
public sealed class UpdateEquipmentTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Now);

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Valid_update_changes_the_fields_and_raises_the_version()
    {
        var stored = await GetEquipment("a1b2c3d4-0000-4000-8000-000000000003");
        var before = DateTimeOffset.UtcNow;

        var response = await PutEquipment(stored.Id, UpdateRequestWithStoredValues(stored) with
        {
            Name = "  Dell Latitude 7450 s novou baterií  ",
            Status = EquipmentStatus.Assigned,
            AssignedTo = "Jana Nováková",
            AssignedDate = Today,
            Note = "Vyměněná baterie.",
        });
        var updated = await AssertOk(response);

        Assert.Equal(
            stored with
            {
                Name = "Dell Latitude 7450 s novou baterií",
                Status = EquipmentStatus.Assigned,
                AssignedTo = "Jana Nováková",
                AssignedDate = Today,
                Note = "Vyměněná baterie.",
                Version = stored.Version + 1,
                UpdatedAt = updated.UpdatedAt,
            },
            updated);
        Assert.InRange(updated.UpdatedAt, before, DateTimeOffset.UtcNow);
        Assert.Equal(updated, await GetEquipment("a1b2c3d4-0000-4000-8000-000000000003"));
    }

    [Fact]
    public async Task Stale_version_is_a_conflict_even_when_fields_are_invalid()
    {
        var stored = await GetEquipment("a1b2c3d4-0000-4000-8000-000000000034");

        var response = await PutEquipment(stored.Id, UpdateRequestWithStoredValues(stored) with
        {
            Name = null,
            Version = 1,
        });

        var problem = await AssertConflict(response);
        Assert.Equal("Záznam se mezitím změnil", problem.Title);
        Assert.Equal(stored, await GetEquipment("a1b2c3d4-0000-4000-8000-000000000034"));
    }

    [Fact]
    public async Task Cancelled_equipment_cannot_be_edited()
    {
        var stored = await GetEquipment("a1b2c3d4-0000-4000-8000-000000000036");

        var response = await PutEquipment(stored.Id, UpdateRequestWithStoredValues(stored) with { Name = "Změněný název" });

        var problem = await AssertConflict(response);
        Assert.Equal("Záznam je zrušený", problem.Title);
        Assert.Equal(stored, await GetEquipment("a1b2c3d4-0000-4000-8000-000000000036"));
    }

    [Fact]
    public async Task Stale_version_comes_before_the_cancelled_rule()
    {
        var stored = await GetEquipment("a1b2c3d4-0000-4000-8000-000000000035");

        var response = await PutEquipment(stored.Id, UpdateRequestWithStoredValues(stored) with { Version = 0 });

        var problem = await AssertConflict(response);
        Assert.Equal("Záznam se mezitím změnil", problem.Title);
    }

    [Fact]
    public async Task Unknown_id_is_a_not_found_problem_naming_the_id()
    {
        var stored = await GetEquipment("a1b2c3d4-0000-4000-8000-000000000040");
        var unknownId = Guid.NewGuid();

        var response = await PutEquipment(unknownId, UpdateRequestWithStoredValues(stored));
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.NotNull(problem);
        Assert.Equal($"Záznam s id {unknownId} neexistuje.", problem.Detail);
    }

    [Fact]
    public async Task Fields_are_validated_as_on_create()
    {
        var stored = await GetEquipment("a1b2c3d4-0000-4000-8000-000000000004");

        var response = await PutEquipment(stored.Id, UpdateRequestWithStoredValues(stored) with { AssignedTo = "   " });

        await AssertValidationProblemAt(response, "AssignedTo");
        Assert.Equal(stored, await GetEquipment("a1b2c3d4-0000-4000-8000-000000000004"));
    }

    [Fact]
    public async Task Inventory_number_can_be_changed_to_a_free_one()
    {
        var stored = await GetEquipment("a1b2c3d4-0000-4000-8000-000000000006");

        var updated = await AssertOk(await PutEquipment(stored.Id, UpdateRequestWithStoredValues(stored) with
        {
            InventoryNumber = "INV-0906",
        }));

        Assert.Equal("INV-0906", updated.InventoryNumber);
    }

    [Theory]
    [InlineData("INV-0900")]
    [InlineData("INV-0001")]
    public async Task Inventory_number_cannot_be_changed_to_one_another_record_has(string inventoryNumber)
    {
        var stored = await GetEquipment("a1b2c3d4-0000-4000-8000-000000000010");

        var response = await PutEquipment(stored.Id, UpdateRequestWithStoredValues(stored) with
        {
            InventoryNumber = inventoryNumber,
        });

        var problem = await AssertValidationProblemAt(response, "InventoryNumber");
        Assert.Equal(["Inventární číslo už používá jiný záznam (počítají se i zrušené)."], problem.Errors["InventoryNumber"]);
    }

    [Fact]
    public async Task Missing_version_is_a_bad_request()
    {
        var stored = await GetEquipment("a1b2c3d4-0000-4000-8000-000000000012");
        var body = JsonSerializer.SerializeToNode(UpdateRequestWithStoredValues(stored), JsonSerializerOptions.Web)!.AsObject();
        body.Remove("version");

        var response = await _client.PutAsJsonAsync($"/api/equipment/{stored.Id}", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(stored, await GetEquipment("a1b2c3d4-0000-4000-8000-000000000012"));
    }

    private async Task<EquipmentResponse> GetEquipment(string id) =>
        (await _client.GetFromJsonAsync<EquipmentResponse>($"/api/equipment/{id}"))!;

    private static UpdateEquipmentRequest UpdateRequestWithStoredValues(EquipmentResponse stored) => new()
    {
        InventoryNumber = stored.InventoryNumber,
        Name = stored.Name,
        CategoryId = stored.CategoryId,
        Status = stored.Status,
        AssignedTo = stored.AssignedTo,
        AssignedDate = stored.AssignedDate,
        PurchaseDate = stored.PurchaseDate,
        PurchasePrice = stored.PurchasePrice,
        WarrantyUntil = stored.WarrantyUntil,
        Note = stored.Note,
        Version = stored.Version,
    };

    private Task<HttpResponseMessage> PutEquipment(Guid id, UpdateEquipmentRequest request) =>
        _client.PutAsJsonAsync($"/api/equipment/{id}", request);

    private static async Task<EquipmentResponse> AssertOk(HttpResponseMessage response)
    {
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync());

        var equipment = await response.Content.ReadFromJsonAsync<EquipmentResponse>();
        Assert.NotNull(equipment);
        return equipment;
    }

    private static async Task<ProblemDetails> AssertConflict(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        return problem;
    }

    private static async Task<ValidationProblemDetails> AssertValidationProblemAt(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal([field], problem.Errors.Keys);
        return problem;
    }
}
