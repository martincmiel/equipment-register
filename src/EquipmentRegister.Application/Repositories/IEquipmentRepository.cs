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

    /// <summary>The equipment with this id, cancelled or not; <c>null</c> if there is none.</summary>
    Task<Equipment?> GetEquipmentByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Adds the equipment unless another record, cancelled ones included, already has its inventory
    /// number. The check and the write happen as one step, so two parallel adds of one number can't
    /// both succeed.
    /// </summary>
    Task<AddEquipmentOutcome> AddEquipmentAsync(Equipment equipment, CancellationToken cancellationToken);

    /// <summary>
    /// Replaces the stored equipment that has the same id, if the stored version is still
    /// <paramref name="expectedVersion"/> and no other record, cancelled ones included, has the inventory
    /// number. The checks and the write happen as one step, so two parallel saves of one version can't
    /// both succeed.
    /// </summary>
    Task<ReplaceEquipmentOutcome> ReplaceEquipmentAsync(
        Equipment equipment,
        int expectedVersion,
        CancellationToken cancellationToken);
}
