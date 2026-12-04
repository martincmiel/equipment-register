using System.Globalization;
using System.Text;
using EquipmentRegister.Application.Dtos;
using EquipmentRegister.Application.Entities;
using EquipmentRegister.Application.Repositories;

namespace EquipmentRegister.Persistence;

public sealed class JsonEquipmentRepository(string dataDirectory) : IEquipmentRepository
{
    private readonly string _filePath = Path.Combine(dataDirectory, "equipment.json");

    // Reads take the lock too: on Windows, replacing the file fails with "Access denied" while
    // another request has it open for reading.
    private readonly SemaphoreSlim _fileLock = new(1, 1);

    public async Task<PagedResult<Equipment>> ListEquipmentPageAsync(
        EquipmentListQuery query,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var allEquipment = await ReadAllEquipmentAsync(cancellationToken);

        var search = string.IsNullOrWhiteSpace(query.Search) ? null : RemoveDiacriticsAndLowercase(query.Search.Trim());
        var matching = allEquipment
            .Where(equipment => query.IncludeCancelled || !equipment.IsDeleted)
            .Where(equipment => query.CategoryId is null || equipment.CategoryId == query.CategoryId)
            .Where(equipment => query.Status is null || equipment.Status == query.Status)
            .Where(equipment => search is null
                || RemoveDiacriticsAndLowercase(equipment.InventoryNumber).Contains(search, StringComparison.Ordinal)
                || RemoveDiacriticsAndLowercase(equipment.Name).Contains(search, StringComparison.Ordinal))
            .ToList();

        // As a long: in an int, (page - 1) * pageSize overflows for a large page number and wraps
        // around to a small or negative offset, so the request would get the first page, not an empty one.
        var offset = (long)(query.Page - 1) * pageSize;
        List<Equipment> page = offset >= matching.Count
            ? []
            : SortEquipment(matching, query.SortBy, query.SortDirection)
                .Skip((int)offset)
                .Take(pageSize)
                .ToList();

        return new PagedResult<Equipment>
        {
            Items = page,
            Page = query.Page,
            PageSize = pageSize,
            TotalCount = matching.Count,
        };
    }

    public async Task<Equipment?> GetEquipmentByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var allEquipment = await ReadAllEquipmentAsync(cancellationToken);

        return allEquipment.FirstOrDefault(equipment => equipment.Id == id);
    }

    public async Task<AddEquipmentOutcome> AddEquipmentAsync(Equipment equipment, CancellationToken cancellationToken)
    {
        // Check and write under one lock: two parallel adds of one number would otherwise both pass
        // the check before either writes.
        await _fileLock.WaitAsync(cancellationToken);

        try
        {
            var allEquipment = await JsonDataFile.ReadListAsync<Equipment>(_filePath, cancellationToken);

            if (allEquipment.Any(stored => stored.InventoryNumber == equipment.InventoryNumber))
            {
                return AddEquipmentOutcome.DuplicateInventoryNumber;
            }

            allEquipment.Add(equipment);
            await JsonDataFile.WriteListAsync(_filePath, allEquipment, cancellationToken);

            return AddEquipmentOutcome.Added;
        }
        finally
        {
            _fileLock.Release();
        }
    }

    public async Task<ReplaceEquipmentOutcome> ReplaceEquipmentAsync(
        Equipment equipment,
        int expectedVersion,
        CancellationToken cancellationToken)
    {
        // The service checked the version already, but on an earlier read: two parallel saves of one
        // version would both pass that check. Only this one, under the lock, stops the second.
        await _fileLock.WaitAsync(cancellationToken);

        try
        {
            var allEquipment = await JsonDataFile.ReadListAsync<Equipment>(_filePath, cancellationToken);
            var index = allEquipment.FindIndex(stored => stored.Id == equipment.Id);

            if (index < 0)
            {
                return ReplaceEquipmentOutcome.NotFound;
            }

            if (allEquipment[index].Version != expectedVersion)
            {
                return ReplaceEquipmentOutcome.VersionConflict;
            }

            if (allEquipment.Any(stored => stored.Id != equipment.Id && stored.InventoryNumber == equipment.InventoryNumber))
            {
                return ReplaceEquipmentOutcome.DuplicateInventoryNumber;
            }

            allEquipment[index] = equipment;
            await JsonDataFile.WriteListAsync(_filePath, allEquipment, cancellationToken);

            return ReplaceEquipmentOutcome.Replaced;
        }
        finally
        {
            _fileLock.Release();
        }
    }

    private async Task<List<Equipment>> ReadAllEquipmentAsync(CancellationToken cancellationToken)
    {
        await _fileLock.WaitAsync(cancellationToken);

        try
        {
            return await JsonDataFile.ReadListAsync<Equipment>(_filePath, cancellationToken);
        }
        finally
        {
            _fileLock.Release();
        }
    }

    private static IEnumerable<Equipment> SortEquipment(
        IEnumerable<Equipment> equipment,
        EquipmentSortColumn sortBy,
        SortDirection direction)
    {
        var ascending = direction == SortDirection.Asc;

        // Not a switch on (sortBy, direction): with CS8524 off, that still builds when a combination
        // is missing, and throws at runtime instead.
        var sorted = sortBy switch
        {
            EquipmentSortColumn.InventoryNumber => ascending
                ? equipment.OrderBy(item => item.InventoryNumber, StringComparer.Ordinal)
                : equipment.OrderByDescending(item => item.InventoryNumber, StringComparer.Ordinal),
            EquipmentSortColumn.Name => ascending
                ? equipment.OrderBy(item => item.Name, CzechStringComparer.IgnoreCase)
                : equipment.OrderByDescending(item => item.Name, CzechStringComparer.IgnoreCase),
            EquipmentSortColumn.Status => ascending
                ? equipment.OrderBy(item => item.Status)
                : equipment.OrderByDescending(item => item.Status),
        };

        // Equal values need a defined order, or paging could show a record twice and skip another.
        // LINQ happens to keep file order, but a database keeps no order at all.
        return sorted.ThenBy(item => item.InventoryNumber, StringComparer.Ordinal);
    }

    // Not a Czech-culture comparison: that treats "Č" and "Ch" as letters of their own, so "ctecka"
    // would not find "Čtečka" and "c" would not find "Chytré".
    private static string RemoveDiacriticsAndLowercase(string text)
    {
        var withoutDiacritics = new StringBuilder(text.Length);

        foreach (var character in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                withoutDiacritics.Append(character);
            }
        }

        return withoutDiacritics.ToString().ToLowerInvariant();
    }
}
