using System.Text.Json.Serialization;

namespace EquipmentRegister.Application.Repositories;

[JsonConverter(typeof(JsonStringEnumConverter<SortDirection>))]
public enum SortDirection
{
    Asc,
    Desc,
}
