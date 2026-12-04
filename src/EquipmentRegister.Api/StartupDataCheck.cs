using EquipmentRegister.Application.Repositories;

namespace EquipmentRegister.Api;

/// <summary>
/// Reads both data files once while the app starts. A wrong data folder or a broken file then stops
/// the app with the file named in the log, instead of serving an empty or failing register.
/// </summary>
public sealed class StartupDataCheck(
    IEquipmentRepository equipmentRepository,
    ICategoryRepository categoryRepository) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var categories = await categoryRepository.ListCategoriesAsync(cancellationToken);
        var allEquipment = await equipmentRepository.ListEquipmentPageAsync(
            new EquipmentListQuery { IncludeCancelled = true },
            pageSize: int.MaxValue,
            cancellationToken);

        // The list looks up each record's category name by id. A duplicate category id would make every
        // list request fail, and a record whose category is missing every page that shows it.
        var categoryIds = new HashSet<Guid>();

        foreach (var category in categories)
        {
            if (!categoryIds.Add(category.Id))
            {
                throw new InvalidDataException($"categories.json contains category {category.Id} more than once.");
            }
        }

        var withUnknownCategory = allEquipment.Items.FirstOrDefault(
            equipment => !categoryIds.Contains(equipment.CategoryId));

        if (withUnknownCategory is not null)
        {
            throw new InvalidDataException(
                $"Equipment {withUnknownCategory.InventoryNumber} has category {withUnknownCategory.CategoryId}, " +
                "which categories.json doesn't contain.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
