using EquipmentRegister.Application.Entities;

namespace EquipmentRegister.Application.Repositories;

public sealed record EquipmentListQuery
{
    public string? Search { get; init; }
    public Guid? CategoryId { get; init; }
    public EquipmentStatus? Status { get; init; }
    public bool IncludeCancelled { get; init; }
    public EquipmentSortColumn SortBy { get; init; } = EquipmentSortColumn.InventoryNumber;
    public SortDirection SortDirection { get; init; } = SortDirection.Asc;
    public int Page { get; init; } = 1;
}
