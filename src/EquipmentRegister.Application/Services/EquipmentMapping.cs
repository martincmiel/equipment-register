using EquipmentRegister.Application.Dtos;
using EquipmentRegister.Application.Entities;

namespace EquipmentRegister.Application.Services;

public static class EquipmentMapping
{
    public static EquipmentListItemResponse MapEquipmentToListItemResponse(
        Equipment equipment,
        string categoryName,
        bool warrantyEndsWithin30Days) => new()
    {
        Id = equipment.Id,
        InventoryNumber = equipment.InventoryNumber,
        Name = equipment.Name,
        CategoryId = equipment.CategoryId,
        CategoryName = categoryName,
        Status = equipment.Status,
        AssignedTo = equipment.AssignedTo,
        WarrantyUntil = equipment.WarrantyUntil,
        WarrantyEndsWithin30Days = warrantyEndsWithin30Days,
        IsDeleted = equipment.IsDeleted,
        Version = equipment.Version,
    };

    // Only for a request that passed validation: the required fields are no longer null here.
    public static Equipment MapValidRequestToNewEquipment(EquipmentRequest request) => new()
    {
        Id = Guid.NewGuid(),
        InventoryNumber = request.InventoryNumber!,
        Name = request.Name!,
        CategoryId = request.CategoryId!.Value,
        Status = request.Status!.Value,
        AssignedTo = request.AssignedTo,
        AssignedDate = request.AssignedDate,
        PurchaseDate = request.PurchaseDate!.Value,
        PurchasePrice = request.PurchasePrice!.Value,
        WarrantyUntil = request.WarrantyUntil,
        Note = request.Note,
        IsDeleted = false,
        DeletedAt = null,
        Version = 1,
        UpdatedAt = DateTimeOffset.UtcNow,
    };

    // Only for a request that passed validation, like the one above.
    public static Equipment MapValidRequestToUpdatedEquipment(Equipment stored, EquipmentRequest request) => new()
    {
        Id = stored.Id,
        InventoryNumber = request.InventoryNumber!,
        Name = request.Name!,
        CategoryId = request.CategoryId!.Value,
        Status = request.Status!.Value,
        AssignedTo = request.AssignedTo,
        AssignedDate = request.AssignedDate,
        PurchaseDate = request.PurchaseDate!.Value,
        PurchasePrice = request.PurchasePrice!.Value,
        WarrantyUntil = request.WarrantyUntil,
        Note = request.Note,
        IsDeleted = stored.IsDeleted,
        DeletedAt = stored.DeletedAt,
        Version = stored.Version + 1,
        UpdatedAt = DateTimeOffset.UtcNow,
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
