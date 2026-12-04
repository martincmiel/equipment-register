using EquipmentRegister.Application.Dtos;
using EquipmentRegister.Application.Repositories;

namespace EquipmentRegister.Application.Services;

public sealed class EquipmentService(IEquipmentRepository equipmentRepository, ICategoryRepository categoryRepository)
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

    public async Task<IReadOnlyList<CategoryResponse>> ListCategoriesAsync(CancellationToken cancellationToken)
    {
        var categories = await categoryRepository.ListCategoriesAsync(cancellationToken);

        return categories.Select(CategoryMapping.MapCategoryToResponse).ToList();
    }
}
