using EquipmentRegister.Application.Dtos;
using EquipmentRegister.Application.Repositories;
using FluentValidation;

namespace EquipmentRegister.Application.Services;

public sealed class EquipmentService(
    IEquipmentRepository equipmentRepository,
    ICategoryRepository categoryRepository,
    IValidator<EquipmentRequest> equipmentRequestValidator)
{
    public const int PageSize = 10;

    public async Task<PagedResult<EquipmentListItemResponse>> ListEquipmentPageAsync(
        EquipmentListQuery query,
        CancellationToken cancellationToken)
    {
        var page = await equipmentRepository.ListEquipmentPageAsync(query, PageSize, cancellationToken);
        var categories = await categoryRepository.ListCategoriesAsync(cancellationToken);
        var categoryNamesById = categories.ToDictionary(category => category.Id, category => category.Name);

        return new PagedResult<EquipmentListItemResponse>
        {
            Items = page.Items
                .Select(equipment => EquipmentMapping.MapEquipmentToListItemResponse(
                    equipment,
                    categoryNamesById[equipment.CategoryId]))
                .ToList(),
            Page = page.Page,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount,
        };
    }

    public async Task<EquipmentResponse?> GetEquipmentByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var equipment = await equipmentRepository.GetEquipmentByIdAsync(id, cancellationToken);

        return equipment is null ? null : EquipmentMapping.MapEquipmentToResponse(equipment);
    }

    public async Task<(CreateEquipmentOutcome Outcome, EquipmentResponse? Equipment, IDictionary<string, string[]>? Errors)>
        CreateEquipmentAsync(EquipmentRequest request, CancellationToken cancellationToken)
    {
        var trimmedRequest = TrimTextFieldsAndTurnBlankIntoNull(request);
        var validation = await equipmentRequestValidator.ValidateAsync(trimmedRequest, cancellationToken);

        if (!validation.IsValid)
        {
            return (CreateEquipmentOutcome.Invalid, null, validation.ToDictionary());
        }

        var equipment = EquipmentMapping.MapValidRequestToNewEquipment(trimmedRequest);
        var outcome = await equipmentRepository.AddEquipmentAsync(equipment, cancellationToken);

        return outcome switch
        {
            AddEquipmentOutcome.Added =>
                (CreateEquipmentOutcome.Created, EquipmentMapping.MapEquipmentToResponse(equipment), null),
            AddEquipmentOutcome.DuplicateInventoryNumber =>
                (CreateEquipmentOutcome.Invalid, null, CreateDuplicateInventoryNumberErrors()),
        };
    }

    public async Task<(UpdateEquipmentOutcome Outcome, EquipmentResponse? Equipment, IDictionary<string, string[]>? Errors)>
        UpdateEquipmentAsync(Guid id, UpdateEquipmentRequest request, CancellationToken cancellationToken)
    {
        var stored = await equipmentRepository.GetEquipmentByIdAsync(id, cancellationToken);

        // Version first: if the record changed since it was read, the user has to reload before
        // anything else applies. Then the cancelled rule, and the fields last: fixing them wouldn't
        // help with either.
        if (stored is null)
        {
            return (UpdateEquipmentOutcome.NotFound, null, null);
        }

        if (stored.Version != request.Version)
        {
            return (UpdateEquipmentOutcome.VersionConflict, null, null);
        }

        if (stored.IsDeleted)
        {
            return (UpdateEquipmentOutcome.Cancelled, null, null);
        }

        var trimmedRequest = TrimTextFieldsAndTurnBlankIntoNull(request);
        var validation = await equipmentRequestValidator.ValidateAsync(trimmedRequest, cancellationToken);

        if (!validation.IsValid)
        {
            return (UpdateEquipmentOutcome.Invalid, null, validation.ToDictionary());
        }

        var updated = EquipmentMapping.MapValidRequestToUpdatedEquipment(stored, trimmedRequest);
        var outcome = await equipmentRepository.ReplaceEquipmentAsync(updated, request.Version, cancellationToken);

        return outcome switch
        {
            ReplaceEquipmentOutcome.Replaced =>
                (UpdateEquipmentOutcome.Updated, EquipmentMapping.MapEquipmentToResponse(updated), null),
            ReplaceEquipmentOutcome.NotFound => (UpdateEquipmentOutcome.NotFound, null, null),
            ReplaceEquipmentOutcome.VersionConflict => (UpdateEquipmentOutcome.VersionConflict, null, null),
            ReplaceEquipmentOutcome.DuplicateInventoryNumber =>
                (UpdateEquipmentOutcome.Invalid, null, CreateDuplicateInventoryNumberErrors()),
        };
    }

    public async Task<IReadOnlyList<CategoryResponse>> ListCategoriesAsync(CancellationToken cancellationToken)
    {
        var categories = await categoryRepository.ListCategoriesAsync(cancellationToken);

        return categories.Select(CategoryMapping.MapCategoryToResponse).ToList();
    }

    private static EquipmentRequest TrimTextFieldsAndTurnBlankIntoNull(EquipmentRequest request) => request with
    {
        InventoryNumber = TrimOrNullIfBlank(request.InventoryNumber),
        Name = TrimOrNullIfBlank(request.Name),
        AssignedTo = TrimOrNullIfBlank(request.AssignedTo),
        Note = TrimOrNullIfBlank(request.Note),
    };

    private static string? TrimOrNullIfBlank(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static Dictionary<string, string[]> CreateDuplicateInventoryNumberErrors() => new()
    {
        [nameof(EquipmentRequest.InventoryNumber)] = ["Inventární číslo už používá jiný záznam (počítají se i zrušené)."],
    };
}
