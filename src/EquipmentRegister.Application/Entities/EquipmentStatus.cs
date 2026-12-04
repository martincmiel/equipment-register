using System.Text.Json.Serialization;

namespace EquipmentRegister.Application.Entities;

// Stored and sent as text ("InStock"): the data files hold statuses that way.
// The declaration order is the sort order of the Status column.
[JsonConverter(typeof(JsonStringEnumConverter<EquipmentStatus>))]
public enum EquipmentStatus
{
    // Powers of two, though a record has one status: the JSON reader and the query-string binder both
    // read "Assigned, InRepair" as Assigned | InRepair. With 0, 1, 2, 3 that would be 3, Retired, and
    // would be saved as such. With these values, combining different names never gives a defined status,
    // so the validator and the binder reject it.
    InStock = 1,
    Assigned = 2,
    InRepair = 4,
    Retired = 8,
}
