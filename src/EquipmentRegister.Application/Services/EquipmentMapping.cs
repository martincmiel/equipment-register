using EquipmentRegister.Application.Dtos;
using EquipmentRegister.Application.Entities;

namespace EquipmentRegister.Application.Services;

public static class EquipmentMapping
{
    public static EquipmentListItemResponse MapEquipmentToListItemResponse(Equipment equipment, string categoryName) => new()
    {
        Id = equipment.Id,
        InventoryNumber = equipment.InventoryNumber,
        Name = equipment.Name,
        CategoryId = equipment.CategoryId,
        CategoryName = categoryName,
        Status = equipment.Status,
        AssignedTo = equipment.AssignedTo,
        IsDeleted = equipment.IsDeleted,
        Version = equipment.Version,
    };
}
