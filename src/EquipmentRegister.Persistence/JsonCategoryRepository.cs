using EquipmentRegister.Application.Entities;
using EquipmentRegister.Application.Repositories;

namespace EquipmentRegister.Persistence;

public sealed class JsonCategoryRepository(string dataDirectory) : ICategoryRepository
{
    private readonly string _filePath = Path.Combine(dataDirectory, "categories.json");

    public async Task<IReadOnlyList<Category>> ListCategoriesAsync(CancellationToken cancellationToken)
    {
        var categories = await JsonDataFile.ReadListAsync<Category>(_filePath, cancellationToken);

        return categories.OrderBy(category => category.Name, CzechStringComparer.IgnoreCase).ToList();
    }
}
