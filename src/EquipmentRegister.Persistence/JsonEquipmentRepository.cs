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

        var page = SortEquipment(matching, query.SortBy, query.SortDirection)
            .Skip((query.Page - 1) * pageSize)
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
        var sorted = sortBy switch
        {
            EquipmentSortColumn.InventoryNumber =>
                SortByKeyInDirection(equipment, item => item.InventoryNumber, StringComparer.Ordinal, direction),
            EquipmentSortColumn.Name =>
                SortByKeyInDirection(equipment, item => item.Name, CzechStringComparer.IgnoreCase, direction),
            EquipmentSortColumn.Status =>
                SortByKeyInDirection(equipment, item => item.Status, Comparer<EquipmentStatus>.Default, direction),
        };

        // Equal values need a defined order, or paging could show a record twice and skip another.
        // LINQ happens to keep file order, but a database keeps no order at all.
        return sorted.ThenBy(item => item.InventoryNumber, StringComparer.Ordinal);
    }

    private static IOrderedEnumerable<Equipment> SortByKeyInDirection<TKey>(
        IEnumerable<Equipment> equipment,
        Func<Equipment, TKey> keySelector,
        IComparer<TKey> comparer,
        SortDirection direction) => direction switch
        {
            SortDirection.Asc => equipment.OrderBy(keySelector, comparer),
            SortDirection.Desc => equipment.OrderByDescending(keySelector, comparer),
        };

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
