namespace EquipmentRegister.Application.Services;

public enum CancelEquipmentOutcome
{
    Cancelled,
    NotFound,
    VersionConflict,
    AlreadyCancelled,
    Assigned,
}
