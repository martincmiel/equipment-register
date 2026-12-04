using EquipmentRegister.Application.Dtos;
using EquipmentRegister.Application.Entities;

namespace EquipmentRegister.Application.Services;

public static class CategoryMapping
{
    public static CategoryResponse MapCategoryToResponse(Category category) => new()
    {
        Id = category.Id,
        Name = category.Name,
    };
}
