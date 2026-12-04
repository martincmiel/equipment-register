using EquipmentRegister.Application.Entities;

namespace EquipmentRegister.Application.Dtos;

// Every field is nullable, required ones too: a missing value then reaches the validator as null and
// gets a Czech message at its field. With non-nullable types, a missing field would either fail the
// whole body with one English error under "$" (the body as a whole, not a field), or silently turn
// a missing price into 0.
public sealed record EquipmentRequest
{
    public string? InventoryNumber { get; init; }
    public string? Name { get; init; }
    public Guid? CategoryId { get; init; }
    public EquipmentStatus? Status { get; init; }
    public string? AssignedTo { get; init; }
    public DateOnly? AssignedDate { get; init; }
    public DateOnly? PurchaseDate { get; init; }
    public decimal? PurchasePrice { get; init; }
    public DateOnly? WarrantyUntil { get; init; }
    public string? Note { get; init; }
}
