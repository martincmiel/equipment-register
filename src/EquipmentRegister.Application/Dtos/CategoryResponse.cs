namespace EquipmentRegister.Application.Dtos;

public sealed record CategoryResponse
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
}
