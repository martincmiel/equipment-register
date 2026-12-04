using System.Text.Json.Serialization;

namespace EquipmentRegister.Application.Repositories;

[JsonConverter(typeof(JsonStringEnumConverter<EquipmentSortColumn>))]
public enum EquipmentSortColumn
{
    InventoryNumber,
    Name,
    Status,
}
