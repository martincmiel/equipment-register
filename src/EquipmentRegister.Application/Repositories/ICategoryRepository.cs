using EquipmentRegister.Application.Entities;

namespace EquipmentRegister.Application.Repositories;

public interface ICategoryRepository
{
    /// <summary>All categories, in Czech alphabetical order by name.</summary>
    Task<IReadOnlyList<Category>> ListCategoriesAsync(CancellationToken cancellationToken);
}
