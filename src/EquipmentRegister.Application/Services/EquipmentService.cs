using EquipmentRegister.Application.Dtos;
using EquipmentRegister.Application.Repositories;

namespace EquipmentRegister.Application.Services;

public sealed class EquipmentService(ICategoryRepository categoryRepository)
{
    public async Task<IReadOnlyList<CategoryResponse>> ListCategoriesAsync(CancellationToken cancellationToken)
    {
        var categories = await categoryRepository.ListCategoriesAsync(cancellationToken);

        return categories.Select(CategoryMapping.MapCategoryToResponse).ToList();
    }
}
