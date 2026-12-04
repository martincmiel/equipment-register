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
}
