using System.Text.Json.Serialization;

namespace EquipmentRegister.Application.Entities;

// Stored and sent as text ("InStock"): the data files hold statuses that way.
// The declaration order is the sort order of the Status column.
[JsonConverter(typeof(JsonStringEnumConverter<EquipmentStatus>))]
public enum EquipmentStatus
{
    InStock,
    Assigned,
    InRepair,
    Retired,
}
