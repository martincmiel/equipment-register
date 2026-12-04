using System.Text.Json;

namespace EquipmentRegister.Persistence;

internal static class JsonDataFile
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static async Task<List<T>> ReadListAsync<T>(string filePath, CancellationToken cancellationToken)
    {
        var json = await File.ReadAllBytesAsync(filePath, cancellationToken);

        try
        {
            return JsonSerializer.Deserialize<List<T>>(json, JsonOptions)
                ?? throw new InvalidDataException($"{filePath} holds null instead of a list.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"{filePath} is not valid: {exception.Message}", exception);
        }
    }
}
