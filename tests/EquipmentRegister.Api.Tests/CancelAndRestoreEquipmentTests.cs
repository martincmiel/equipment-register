using System.Net;
using System.Net.Http.Json;
using EquipmentRegister.Application.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace EquipmentRegister.Api.Tests;

// Each test changes a record of its own, so the tests don't depend on their order.
public sealed class CancelAndRestoreEquipmentTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Cancel_marks_the_record_cancelled_and_raises_the_version()
    {
        var stored = await GetEquipment("a1b2c3d4-0000-4000-8000-000000000003");
        var before = DateTimeOffset.UtcNow;

        var cancelled = await AssertOk(await PostAction(stored.Id, "cancel", stored.Version));

        Assert.Equal(
            stored with
            {
                IsDeleted = true,
                DeletedAt = cancelled.DeletedAt,
                Version = stored.Version + 1,
                UpdatedAt = cancelled.UpdatedAt,
            },
            cancelled);
        Assert.InRange(cancelled.DeletedAt!.Value, before, DateTimeOffset.UtcNow);
        Assert.InRange(cancelled.UpdatedAt, before, DateTimeOffset.UtcNow);
        Assert.Equal(cancelled, await GetEquipment("a1b2c3d4-0000-4000-8000-000000000003"));
    }

    [Fact]
    public async Task Assigned_equipment_cannot_be_cancelled()
    {
        var stored = await GetEquipment("a1b2c3d4-0000-4000-8000-000000000001");

        var problem = await AssertConflict(await PostAction(stored.Id, "cancel", stored.Version));

        Assert.Equal("Přidělené vybavení nelze zrušit", problem.Title);
        Assert.Equal(stored, await GetEquipment("a1b2c3d4-0000-4000-8000-000000000001"));
    }

    [Fact]
    public async Task Cancel_with_a_stale_version_is_a_conflict()
    {
        // INV-0034 is at version 7, and Assigned too: the version is checked first.
        var stored = await GetEquipment("a1b2c3d4-0000-4000-8000-000000000034");

        var problem = await AssertConflict(await PostAction(stored.Id, "cancel", 1));

        Assert.Equal("Záznam se mezitím změnil", problem.Title);
        Assert.Equal(stored, await GetEquipment("a1b2c3d4-0000-4000-8000-000000000034"));
    }

    [Fact]
    public async Task Cancelled_equipment_cannot_be_cancelled_again()
    {
        var stored = await GetEquipment("a1b2c3d4-0000-4000-8000-000000000035");

        var problem = await AssertConflict(await PostAction(stored.Id, "cancel", stored.Version));

        Assert.Equal("Záznam je už zrušený", problem.Title);
        Assert.Equal(stored, await GetEquipment("a1b2c3d4-0000-4000-8000-000000000035"));
    }

    [Fact]
    public async Task Restore_brings_the_record_back_and_raises_the_version()
    {
        var stored = await GetEquipment("a1b2c3d4-0000-4000-8000-000000000036");
        var before = DateTimeOffset.UtcNow;

        var restored = await AssertOk(await PostAction(stored.Id, "restore", stored.Version));

        Assert.Equal(
            stored with
            {
                IsDeleted = false,
                DeletedAt = null,
                Version = stored.Version + 1,
                UpdatedAt = restored.UpdatedAt,
            },
            restored);
        Assert.InRange(restored.UpdatedAt, before, DateTimeOffset.UtcNow);
        Assert.Equal(restored, await GetEquipment("a1b2c3d4-0000-4000-8000-000000000036"));
    }

    [Fact]
    public async Task Active_equipment_cannot_be_restored()
    {
        var stored = await GetEquipment("a1b2c3d4-0000-4000-8000-000000000002");

        var problem = await AssertConflict(await PostAction(stored.Id, "restore", stored.Version));

        Assert.Equal("Záznam není zrušený", problem.Title);
        Assert.Equal(stored, await GetEquipment("a1b2c3d4-0000-4000-8000-000000000002"));
    }

    [Fact]
    public async Task Restore_with_a_stale_version_is_a_conflict()
    {
        // INV-0034 is at version 7, and not cancelled either: the version is checked first.
        var stored = await GetEquipment("a1b2c3d4-0000-4000-8000-000000000034");

        var problem = await AssertConflict(await PostAction(stored.Id, "restore", 1));

        Assert.Equal("Záznam se mezitím změnil", problem.Title);
        Assert.Equal(stored, await GetEquipment("a1b2c3d4-0000-4000-8000-000000000034"));
    }

    [Theory]
    [InlineData("cancel")]
    [InlineData("restore")]
    public async Task Unknown_id_is_a_not_found_problem_naming_the_id(string action)
    {
        var unknownId = Guid.NewGuid();

        var response = await PostAction(unknownId, action, 1);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.NotNull(problem);
        Assert.Equal($"Záznam s id {unknownId} neexistuje.", problem.Detail);
    }

    [Theory]
    [InlineData("cancel", "a1b2c3d4-0000-4000-8000-000000000006")]
    [InlineData("restore", "a1b2c3d4-0000-4000-8000-000000000037")]
    public async Task Missing_version_is_a_bad_request(string action, string id)
    {
        var stored = await GetEquipment(id);

        var response = await _client.PostAsJsonAsync($"/api/equipment/{id}/{action}", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(stored, await GetEquipment(id));
    }

    private async Task<EquipmentResponse> GetEquipment(string id) =>
        (await _client.GetFromJsonAsync<EquipmentResponse>($"/api/equipment/{id}"))!;

    private Task<HttpResponseMessage> PostAction(Guid id, string action, int version) =>
        _client.PostAsJsonAsync(
            $"/api/equipment/{id}/{action}",
            new CancelOrRestoreEquipmentRequest { Version = version });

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
}
