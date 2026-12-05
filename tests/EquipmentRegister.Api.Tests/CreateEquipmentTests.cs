using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using EquipmentRegister.Application.Dtos;
using EquipmentRegister.Application.Entities;
using Microsoft.AspNetCore.Mvc;

namespace EquipmentRegister.Api.Tests;

public sealed class CreateEquipmentTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly Guid NotebookCategoryId = Guid.Parse("6f1f6d0c-1b1e-4c55-9a0a-000000000001");
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Now);
    private static int _lastInventoryNumber = 1000;

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Valid_equipment_is_created_with_version_1_and_its_location()
    {
        var request = ValidAssignedRequest() with { Note = "Včetně dokovací stanice." };
        var before = DateTimeOffset.UtcNow;

        var response = await PostEquipment(request);
        var created = await AssertCreated(response);

        Assert.Equal(
            new EquipmentResponse
            {
                Id = created.Id,
                InventoryNumber = request.InventoryNumber!,
                Name = request.Name!,
                CategoryId = NotebookCategoryId,
                Status = EquipmentStatus.Assigned,
                AssignedTo = request.AssignedTo,
                AssignedDate = request.AssignedDate,
                PurchaseDate = request.PurchaseDate!.Value,
                PurchasePrice = request.PurchasePrice!.Value,
                WarrantyUntil = request.WarrantyUntil,
                Note = request.Note,
                IsDeleted = false,
                DeletedAt = null,
                Version = 1,
                UpdatedAt = created.UpdatedAt,
            },
            created);
        Assert.InRange(created.UpdatedAt, before, DateTimeOffset.UtcNow);
        Assert.Equal($"/api/equipment/{created.Id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal(created, await _client.GetFromJsonAsync<EquipmentResponse>(response.Headers.Location));
    }

    [Fact]
    public async Task Text_is_trimmed_and_blank_text_counts_as_empty()
    {
        var request = ValidRequest();

        var created = await AssertCreated(await PostEquipment(request with
        {
            InventoryNumber = $"  {request.InventoryNumber}  ",
            Name = "  Dell Latitude 7450  ",
            AssignedTo = "   ",
            Note = "   ",
        }));

        Assert.Equal(request.InventoryNumber, created.InventoryNumber);
        Assert.Equal("Dell Latitude 7450", created.Name);
        Assert.Null(created.AssignedTo);
        Assert.Null(created.Note);
    }

    [Fact]
    public async Task Every_field_error_comes_back_in_the_first_response()
    {
        var response = await PostEquipment(ValidRequest() with
        {
            Name = null,
            Status = EquipmentStatus.Assigned,
            PurchasePrice = -1m,
        });

        var problem = await AssertValidationProblem(response);
        Assert.Equal(["AssignedDate", "AssignedTo", "Name", "PurchasePrice"], problem.Errors.Keys.Order());
    }

    [Theory]
    [InlineData("0")]
    [InlineData("4567.89")]
    public async Task Boundary_values_are_accepted(string price)
    {
        var response = await PostEquipment(ValidRequest() with
        {
            Name = new string('N', 100),
            Status = EquipmentStatus.Assigned,
            AssignedTo = new string('J', 100),
            AssignedDate = Today,
            PurchaseDate = Today,
            PurchasePrice = decimal.Parse(price, CultureInfo.InvariantCulture),
            WarrantyUntil = Today,
            Note = new string('n', 1000),
        });

        await AssertCreated(response);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("INV-42")]
    [InlineData("inv-0042")]
    [InlineData("INV-00042")]
    [InlineData("INV-١٢٣٤")]
    public async Task Inventory_number_is_required_in_the_form_INV_and_four_digits(string? inventoryNumber)
    {
        var response = await PostEquipment(ValidRequest() with { InventoryNumber = inventoryNumber });

        await AssertValidationProblemAt(response, "InventoryNumber");
    }

    [Theory]
    [InlineData("INV-0900")]
    [InlineData("INV-0001")]
    public async Task Inventory_number_must_be_unique_including_cancelled_records(string inventoryNumber)
    {
        var response = await PostEquipment(ValidRequest() with { InventoryNumber = inventoryNumber });

        var problem = await AssertValidationProblemAt(response, "InventoryNumber");
        Assert.Equal("Neplatné údaje", problem.Title);
        Assert.Equal(["Inventární číslo už používá jiný záznam (počítají se i zrušené)."], problem.Errors["InventoryNumber"]);
    }

    public static TheoryData<string?> InvalidNames => new() { null, "   ", new string('N', 101) };

    [Theory]
    [MemberData(nameof(InvalidNames))]
    public async Task Name_is_required_and_at_most_100_characters(string? name)
    {
        var response = await PostEquipment(ValidRequest() with { Name = name });

        await AssertValidationProblemAt(response, "Name");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    [InlineData("6f1f6d0c-1b1e-4c55-9a0a-000000000099")]
    public async Task Category_is_required_and_must_exist(string? categoryId)
    {
        var response = await PostEquipment(ValidRequest() with
        {
            CategoryId = categoryId is null ? null : Guid.Parse(categoryId),
        });

        await AssertValidationProblemAt(response, "CategoryId");
    }

    [Theory]
    [InlineData(null)]
    [InlineData(99)]
    public async Task Status_is_required_and_must_be_known(int? status)
    {
        var response = await PostEquipment(ValidRequest() with { Status = (EquipmentStatus?)status });

        await AssertValidationProblemAt(response, "Status");
    }

    [Theory]
    [InlineData("\"Assigned, InRepair\"")]
    [InlineData("0")]
    public async Task Status_combinations_and_zero_are_rejected(string statusJson)
    {
        var body = JsonSerializer.SerializeToNode(ValidRequest(), JsonSerializerOptions.Web)!.AsObject();
        body["status"] = JsonNode.Parse(statusJson);

        var response = await _client.PostAsJsonAsync("/api/equipment", body);

        await AssertValidationProblemAt(response, "Status");
    }

    public static TheoryData<string?, int?, string> AssignedWithoutPersonOrDate => new()
    {
        { null, -10, "AssignedTo" },
        { new string('J', 101), -10, "AssignedTo" },
        { "Jana Nováková", null, "AssignedDate" },
    };

    [Theory]
    [MemberData(nameof(AssignedWithoutPersonOrDate))]
    public async Task Assigned_requires_a_person_and_an_assignment_date(
        string? assignedTo,
        int? assignedDaysFromToday,
        string expectedField)
    {
        var response = await PostEquipment(ValidRequest() with
        {
            Status = EquipmentStatus.Assigned,
            AssignedTo = assignedTo,
            AssignedDate = assignedDaysFromToday is null ? null : Today.AddDays(assignedDaysFromToday.Value),
        });

        await AssertValidationProblemAt(response, expectedField);
    }

    [Theory]
    [InlineData(EquipmentStatus.InStock, "Jana Nováková", null, "AssignedTo")]
    [InlineData(EquipmentStatus.InRepair, null, -10, "AssignedDate")]
    [InlineData(EquipmentStatus.Retired, "Jana Nováková", null, "AssignedTo")]
    public async Task Other_statuses_require_no_person_and_no_assignment_date(
        EquipmentStatus status,
        string? assignedTo,
        int? assignedDaysFromToday,
        string expectedField)
    {
        var response = await PostEquipment(ValidRequest() with
        {
            Status = status,
            AssignedTo = assignedTo,
            AssignedDate = assignedDaysFromToday is null ? null : Today.AddDays(assignedDaysFromToday.Value),
        });

        await AssertValidationProblemAt(response, expectedField);
    }

    [Fact]
    public async Task Assignment_date_cannot_be_before_the_purchase_date()
    {
        var request = ValidAssignedRequest();

        var response = await PostEquipment(request with { AssignedDate = request.PurchaseDate!.Value.AddDays(-1) });

        await AssertValidationProblemAt(response, "AssignedDate");
    }

    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    public async Task Purchase_date_is_required_and_not_in_the_future(int? purchaseDaysFromToday)
    {
        var response = await PostEquipment(ValidRequest() with
        {
            PurchaseDate = purchaseDaysFromToday is null ? null : Today.AddDays(purchaseDaysFromToday.Value),
        });

        await AssertValidationProblemAt(response, "PurchaseDate");
    }

    [Fact]
    public async Task Warranty_cannot_end_before_the_purchase_date()
    {
        var request = ValidRequest();

        var response = await PostEquipment(request with { WarrantyUntil = request.PurchaseDate!.Value.AddDays(-1) });

        await AssertValidationProblemAt(response, "WarrantyUntil");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("-0.01")]
    [InlineData("1.234")]
    public async Task Price_is_required_not_negative_and_has_at_most_two_decimals(string? price)
    {
        var response = await PostEquipment(ValidRequest() with
        {
            PurchasePrice = price is null ? null : decimal.Parse(price, CultureInfo.InvariantCulture),
        });

        await AssertValidationProblemAt(response, "PurchasePrice");
    }

    [Fact]
    public async Task Price_is_at_most_999_999_999_99()
    {
        await AssertCreated(await PostEquipment(ValidRequest() with { PurchasePrice = 999_999_999.99m }));

        var response = await PostEquipment(ValidRequest() with { PurchasePrice = 1_000_000_000m });

        await AssertValidationProblemAt(response, "PurchasePrice");
    }

    [Fact]
    public async Task Price_sent_as_text_is_rejected()
    {
        var body = JsonSerializer.SerializeToNode(ValidRequest(), JsonSerializerOptions.Web)!.AsObject();
        body["purchasePrice"] = "25990";

        var response = await _client.PostAsJsonAsync("/api/equipment", body);

        var problem = await AssertValidationProblem(response);
        Assert.Contains("$.purchasePrice", problem.Errors.Keys);
    }

    [Fact]
    public async Task Note_is_at_most_1000_characters()
    {
        var response = await PostEquipment(ValidRequest() with { Note = new string('n', 1001) });

        await AssertValidationProblemAt(response, "Note");
    }

    [Fact]
    public async Task Saving_keeps_the_existing_records_byte_for_byte()
    {
        var handOffFile = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "data", "equipment.json"));

        await AssertCreated(await PostEquipment(ValidRequest() with { Name = "Čtečka – \"nová\"" }));

        var savedFile = await File.ReadAllTextAsync(Path.Combine(factory.DataDirectory, "equipment.json"));
        Assert.StartsWith(handOffFile[..(handOffFile.LastIndexOf('}') + 1)], savedFile);
        Assert.Contains("    \"name\": \"Čtečka – \\\"nová\\\"\",\n", savedFile);
        Assert.EndsWith("  }\n]\n", savedFile);
    }

    private static EquipmentRequest ValidRequest() => new()
    {
        InventoryNumber = $"INV-{Interlocked.Increment(ref _lastInventoryNumber):0000}",
        Name = "Dell Latitude 7450",
        CategoryId = NotebookCategoryId,
        Status = EquipmentStatus.InStock,
        PurchaseDate = Today.AddDays(-30),
        PurchasePrice = 25990m,
        WarrantyUntil = Today.AddDays(-30).AddYears(2),
    };

    private static EquipmentRequest ValidAssignedRequest() => ValidRequest() with
    {
        Status = EquipmentStatus.Assigned,
        AssignedTo = "Jana Nováková",
        AssignedDate = Today.AddDays(-10),
    };

    private Task<HttpResponseMessage> PostEquipment(EquipmentRequest request) =>
        _client.PostAsJsonAsync("/api/equipment", request);

    private static async Task<EquipmentResponse> AssertCreated(HttpResponseMessage response)
    {
        Assert.True(response.StatusCode == HttpStatusCode.Created, await response.Content.ReadAsStringAsync());

        var created = await response.Content.ReadFromJsonAsync<EquipmentResponse>();
        Assert.NotNull(created);
        return created;
    }

    private static async Task<ValidationProblemDetails> AssertValidationProblem(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        return problem;
    }

    private static async Task<ValidationProblemDetails> AssertValidationProblemAt(HttpResponseMessage response, string field)
    {
        var problem = await AssertValidationProblem(response);

        Assert.Equal([field], problem.Errors.Keys);
        return problem;
    }
}
