namespace EquipmentRegister.Application.Entities;

public sealed class Category
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
}
