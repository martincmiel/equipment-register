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

    public static EquipmentResponse MapEquipmentToResponse(Equipment equipment) => new()
    {
        Id = equipment.Id,
        InventoryNumber = equipment.InventoryNumber,
        Name = equipment.Name,
        CategoryId = equipment.CategoryId,
        Status = equipment.Status,
        AssignedTo = equipment.AssignedTo,
        AssignedDate = equipment.AssignedDate,
        PurchaseDate = equipment.PurchaseDate,
        PurchasePrice = equipment.PurchasePrice,
        WarrantyUntil = equipment.WarrantyUntil,
        Note = equipment.Note,
        IsDeleted = equipment.IsDeleted,
        DeletedAt = equipment.DeletedAt,
        Version = equipment.Version,
        UpdatedAt = equipment.UpdatedAt,
    };
}
