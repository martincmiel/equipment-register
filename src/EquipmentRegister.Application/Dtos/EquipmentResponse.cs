using EquipmentRegister.Application.Entities;

namespace EquipmentRegister.Application.Dtos;

public sealed record EquipmentResponse
{
    public required Guid Id { get; init; }
    public required string InventoryNumber { get; init; }
    public required string Name { get; init; }
    public required Guid CategoryId { get; init; }
    public required EquipmentStatus Status { get; init; }
    public required string? AssignedTo { get; init; }
    public required DateOnly? AssignedDate { get; init; }
    public required DateOnly PurchaseDate { get; init; }
    public required decimal PurchasePrice { get; init; }
    public required DateOnly? WarrantyUntil { get; init; }
    public required string? Note { get; init; }
    public required bool IsDeleted { get; init; }
    public required DateTimeOffset? DeletedAt { get; init; }
    public required int Version { get; init; }
    public required DateTimeOffset UpdatedAt { get; init; }
}
