using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace EquipmentRegister.Persistence;

internal static class JsonDataFile
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        // The hand-off files use \n and keep "š", "–" and "\"" as they are. The defaults write \r\n on
        // Windows and escape those as \u0161, \u2013 and \u0022. "Unsafe" refers to putting the
        // JSON inside HTML, which a data file never is.
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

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

    // Writing the file in place would leave it cut off if the app or the machine stops halfway, and
    // the app would then not start. So: a temp file in the same folder (a move to another drive is a
    // copy plus a delete), flushed to disk (otherwise the OS may store the rename before the data),
    // then renamed over the original.
    public static async Task WriteListAsync<T>(string filePath, List<T> items, CancellationToken cancellationToken)
    {
        var tempFilePath = filePath + ".tmp";
        var json = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(items, JsonOptions) + "\n");

        await using (var stream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await stream.WriteAsync(json, cancellationToken);
            stream.Flush(flushToDisk: true);
        }

        File.Move(tempFilePath, filePath, overwrite: true);
    }
}
