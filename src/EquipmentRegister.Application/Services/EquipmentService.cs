using System.Diagnostics;
using EquipmentRegister.Application.Dtos;
using EquipmentRegister.Application.Entities;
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

    public async Task<(CancelEquipmentOutcome Outcome, EquipmentResponse? Equipment)> CancelEquipmentAsync(
        Guid id,
        CancelOrRestoreEquipmentRequest request,
        CancellationToken cancellationToken)
    {
        var stored = await equipmentRepository.GetEquipmentByIdAsync(id, cancellationToken);

        if (stored is null)
        {
            return (CancelEquipmentOutcome.NotFound, null);
        }

        // Version first, as in UpdateEquipmentAsync. INV-0034 in the hand-off data is Assigned and at
        // version 7: a cancel with version 1 has to say the record changed, not that it's assigned.
        if (stored.Version != request.Version)
        {
            return (CancelEquipmentOutcome.VersionConflict, null);
        }

        if (stored.IsDeleted)
        {
            return (CancelEquipmentOutcome.AlreadyCancelled, null);
        }

        if (stored.Status == EquipmentStatus.Assigned)
        {
            return (CancelEquipmentOutcome.Assigned, null);
        }

        var now = DateTimeOffset.UtcNow;
        stored.IsDeleted = true;
        stored.DeletedAt = now;
        stored.Version += 1;
        stored.UpdatedAt = now;

        var outcome = await equipmentRepository.ReplaceEquipmentAsync(stored, request.Version, cancellationToken);

        return outcome switch
        {
            ReplaceEquipmentOutcome.Replaced =>
                (CancelEquipmentOutcome.Cancelled, EquipmentMapping.MapEquipmentToResponse(stored)),
            ReplaceEquipmentOutcome.NotFound => (CancelEquipmentOutcome.NotFound, null),
            ReplaceEquipmentOutcome.VersionConflict => (CancelEquipmentOutcome.VersionConflict, null),
            ReplaceEquipmentOutcome.DuplicateInventoryNumber => throw CreateDuplicateInventoryNumberInFileException(stored),
        };
    }

    public async Task<(RestoreEquipmentOutcome Outcome, EquipmentResponse? Equipment)> RestoreEquipmentAsync(
        Guid id,
        CancelOrRestoreEquipmentRequest request,
        CancellationToken cancellationToken)
    {
        var stored = await equipmentRepository.GetEquipmentByIdAsync(id, cancellationToken);

        if (stored is null)
        {
            return (RestoreEquipmentOutcome.NotFound, null);
        }

        if (stored.Version != request.Version)
        {
            return (RestoreEquipmentOutcome.VersionConflict, null);
        }

        if (!stored.IsDeleted)
        {
            return (RestoreEquipmentOutcome.NotCancelled, null);
        }

        stored.IsDeleted = false;
        stored.DeletedAt = null;
        stored.Version += 1;
        stored.UpdatedAt = DateTimeOffset.UtcNow;

        var outcome = await equipmentRepository.ReplaceEquipmentAsync(stored, request.Version, cancellationToken);

        return outcome switch
        {
            ReplaceEquipmentOutcome.Replaced =>
                (RestoreEquipmentOutcome.Restored, EquipmentMapping.MapEquipmentToResponse(stored)),
            ReplaceEquipmentOutcome.NotFound => (RestoreEquipmentOutcome.NotFound, null),
            ReplaceEquipmentOutcome.VersionConflict => (RestoreEquipmentOutcome.VersionConflict, null),
            ReplaceEquipmentOutcome.DuplicateInventoryNumber => throw CreateDuplicateInventoryNumberInFileException(stored),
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

    // Cancel and restore keep the inventory number, and every save checks it is unique, so another
    // record can only have it if someone edited the data file by hand.
    private static UnreachableException CreateDuplicateInventoryNumberInFileException(Equipment equipment) => new(
        $"Another record in the data file has inventory number {equipment.InventoryNumber}.");
}
