using System.Net.Http.Json;
using EquipmentRegister.Application.Dtos;

namespace EquipmentRegister.Api.Tests;

public sealed class ListCategoriesTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Categories_come_in_Czech_alphabetical_order()
    {
        var categories = await _client.GetFromJsonAsync<List<CategoryResponse>>("/api/categories");

        Assert.NotNull(categories);
        Assert.Equal(
            ["Čtečka", "Dokovací stanice", "Chytré hodinky", "Mobilní telefon", "Monitor", "Notebook", "Příslušenství", "Tablet"],
            categories.Select(category => category.Name));
    }
}
