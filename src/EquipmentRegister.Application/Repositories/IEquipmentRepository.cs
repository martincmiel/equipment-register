using EquipmentRegister.Application.Dtos;
using EquipmentRegister.Application.Entities;

namespace EquipmentRegister.Application.Repositories;

public interface IEquipmentRepository
{
    /// <summary>
    /// One page of the equipment that matches the query, and the count of all matches. Search looks in
    /// the inventory number and the name and ignores case and diacritics. Names sort in Czech
    /// alphabetical order, and equal values are ordered by inventory number.
    /// </summary>
    Task<PagedResult<Equipment>> ListEquipmentPageAsync(
        EquipmentListQuery query,
        int pageSize,
        CancellationToken cancellationToken);
}
