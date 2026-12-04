namespace EquipmentRegister.Application.Dtos;

public sealed record UpdateEquipmentRequest : EquipmentRequest
{
    public required int Version { get; init; }
}
