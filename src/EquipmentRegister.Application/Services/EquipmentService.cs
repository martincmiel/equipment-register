using System.Diagnostics;
using EquipmentRegister.Application.Dtos;
using EquipmentRegister.Application.Entities;
using EquipmentRegister.Application.Repositories;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace EquipmentRegister.Application.Services;

public sealed class EquipmentService(
    IEquipmentRepository equipmentRepository,
    ICategoryRepository categoryRepository,
    IValidator<EquipmentRequest> equipmentRequestValidator,
    ILogger<EquipmentService> logger)
{
    public const int PageSize = 10;

    private const string OutdatedVersionReason = "the version is outdated";

    public async Task<PagedResult<EquipmentListItemResponse>> ListEquipmentPageAsync(
        EquipmentListQuery query,
        CancellationToken cancellationToken)
    {
        var page = await equipmentRepository.ListEquipmentPageAsync(query, PageSize, cancellationToken);
        var categories = await categoryRepository.ListCategoriesAsync(cancellationToken);
        var categoryNamesById = categories.ToDictionary(category => category.Id, category => category.Name);
        var today = DateOnly.FromDateTime(DateTime.Now);

        return new PagedResult<EquipmentListItemResponse>
        {
            Items = page.Items
                .Select(equipment => EquipmentMapping.MapEquipmentToListItemResponse(
                    equipment,
                    categoryNamesById[equipment.CategoryId],
                    IsWarrantyEndingWithin30Days(equipment, today)))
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

        // Logged here, not in the switch: a case that logs needs a switch statement, and a switch
        // statement builds even with an outcome missing. CS8509 checks only switch expressions.
        if (outcome == AddEquipmentOutcome.Added)
        {
            LogSavedChange(equipment, "created");
        }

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
            LogRefusedChange(stored, "updated", request.Version, OutdatedVersionReason);
            return (UpdateEquipmentOutcome.VersionConflict, null, null);
        }

        if (stored.IsDeleted)
        {
            LogRefusedChange(stored, "updated", request.Version, "the record is cancelled");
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

        if (outcome == ReplaceEquipmentOutcome.Replaced)
        {
            LogSavedChange(updated, "updated");
        }
        else if (outcome == ReplaceEquipmentOutcome.VersionConflict)
        {
            LogRefusedChange(stored, "updated", request.Version, OutdatedVersionReason);
        }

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

        // Version first, as in UpdateEquipmentAsync: an Assigned record cancelled with a stale version
        // must say the record changed, not that it's assigned.
        if (stored.Version != request.Version)
        {
            LogRefusedChange(stored, "cancelled", request.Version, OutdatedVersionReason);
            return (CancelEquipmentOutcome.VersionConflict, null);
        }

        if (stored.IsDeleted)
        {
            LogRefusedChange(stored, "cancelled", request.Version, "the record is already cancelled");
            return (CancelEquipmentOutcome.AlreadyCancelled, null);
        }

        if (stored.Status == EquipmentStatus.Assigned)
        {
            LogRefusedChange(stored, "cancelled", request.Version, "the equipment is assigned");
            return (CancelEquipmentOutcome.Assigned, null);
        }

        var now = DateTimeOffset.UtcNow;
        stored.IsDeleted = true;
        stored.DeletedAt = now;
        stored.Version += 1;
        stored.UpdatedAt = now;

        var outcome = await equipmentRepository.ReplaceEquipmentAsync(stored, request.Version, cancellationToken);

        if (outcome == ReplaceEquipmentOutcome.Replaced)
        {
            LogSavedChange(stored, "cancelled");
        }
        else if (outcome == ReplaceEquipmentOutcome.VersionConflict)
        {
            LogRefusedChange(stored, "cancelled", request.Version, OutdatedVersionReason);
        }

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
            LogRefusedChange(stored, "restored", request.Version, OutdatedVersionReason);
            return (RestoreEquipmentOutcome.VersionConflict, null);
        }

        if (!stored.IsDeleted)
        {
            LogRefusedChange(stored, "restored", request.Version, "the record is not cancelled");
            return (RestoreEquipmentOutcome.NotCancelled, null);
        }

        stored.IsDeleted = false;
        stored.DeletedAt = null;
        stored.Version += 1;
        stored.UpdatedAt = DateTimeOffset.UtcNow;

        var outcome = await equipmentRepository.ReplaceEquipmentAsync(stored, request.Version, cancellationToken);

        if (outcome == ReplaceEquipmentOutcome.Replaced)
        {
            LogSavedChange(stored, "restored");
        }
        else if (outcome == ReplaceEquipmentOutcome.VersionConflict)
        {
            LogRefusedChange(stored, "restored", request.Version, OutdatedVersionReason);
        }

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

    private static bool IsWarrantyEndingWithin30Days(Equipment equipment, DateOnly today) =>
        !equipment.IsDeleted
        && equipment.WarrantyUntil is { } warrantyUntil
        && warrantyUntil >= today
        && warrantyUntil <= today.AddDays(30);

    private void LogSavedChange(Equipment equipment, string change) => logger.LogInformation(
        "Equipment {InventoryNumber} ({EquipmentId}) {Change}, now version {Version}",
        equipment.InventoryNumber,
        equipment.Id,
        change,
        equipment.Version);

    private void LogRefusedChange(Equipment stored, string change, int sentVersion, string reason) => logger.LogInformation(
        "Equipment {InventoryNumber} ({EquipmentId}) not {Change}: {Reason} (version sent: {SentVersion})",
        stored.InventoryNumber,
        stored.Id,
        change,
        reason,
        sentVersion);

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
