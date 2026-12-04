namespace EquipmentRegister.Application.Entities;

// Every property is required, nullable ones too: a record in the file that lacks a field then fails
// to load, instead of being saved back without it.
public sealed class Equipment
{
    public required Guid Id { get; init; }
    public required string InventoryNumber { get; set; }
    public required string Name { get; set; }
    public required Guid CategoryId { get; set; }
    public required EquipmentStatus Status { get; set; }
    public required string? AssignedTo { get; set; }
    public required DateOnly? AssignedDate { get; set; }
    public required DateOnly PurchaseDate { get; set; }
    public required decimal PurchasePrice { get; set; }
    public required DateOnly? WarrantyUntil { get; set; }
    public required string? Note { get; set; }
    public required bool IsDeleted { get; set; }
    public required DateTimeOffset? DeletedAt { get; set; }
    public required int Version { get; set; }
    public required DateTimeOffset UpdatedAt { get; set; }
}
