using System.Text.Json.Nodes;

namespace EquipmentRegister.Api.Tests;

public sealed class StartupDataCheckTests
{
    [Theory]
    [InlineData("equipment.json")]
    [InlineData("categories.json")]
    public async Task Missing_data_file_stops_the_app_from_starting(string fileName)
    {
        await using var factory = new ApiFactory();
        File.Delete(Path.Combine(factory.DataDirectory, fileName));

        var exception = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains(fileName, exception.Message);
    }

    [Theory]
    [InlineData("equipment.json", "[{ \"id\": ")]
    [InlineData("equipment.json", "[{}]")]
    [InlineData("categories.json", "{}")]
    [InlineData("categories.json", "null")]
    public async Task Invalid_data_file_stops_the_app_from_starting(string fileName, string content)
    {
        await using var factory = new ApiFactory();
        await File.WriteAllTextAsync(Path.Combine(factory.DataDirectory, fileName), content);

        var exception = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains(fileName, exception.Message);
    }

    [Fact]
    public async Task Equipment_in_a_category_that_does_not_exist_stops_the_app_from_starting()
    {
        await using var factory = new ApiFactory();
        await File.WriteAllTextAsync(Path.Combine(factory.DataDirectory, "categories.json"), "[]");

        var exception = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains("INV-0001", exception.Message);
        Assert.Contains("6f1f6d0c-1b1e-4c55-9a0a-000000000001", exception.Message);
    }

    [Fact]
    public async Task Category_listed_twice_stops_the_app_from_starting()
    {
        await using var factory = new ApiFactory();
        var filePath = Path.Combine(factory.DataDirectory, "categories.json");
        var categories = JsonNode.Parse(await File.ReadAllTextAsync(filePath))!.AsArray();
        categories.Add(categories[0]!.DeepClone());
        await File.WriteAllTextAsync(filePath, categories.ToJsonString());

        var exception = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains("categories.json", exception.Message);
        Assert.Contains("6f1f6d0c-1b1e-4c55-9a0a-000000000001", exception.Message);
    }
}
