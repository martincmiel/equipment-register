namespace EquipmentRegister.Application.Dtos;

public sealed record CancelOrRestoreEquipmentRequest
{
    public required int Version { get; init; }
}
