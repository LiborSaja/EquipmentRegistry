using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace EquipmentRegistry.DataAccess.Storage;

/// <summary>
/// Reads and writes JSON data files. Writes are atomic: the file is either the old one or the new one,
/// never half-written.
/// </summary>
public class JsonFileStore(ILogger<JsonFileStore> logger)
{
    private const string TempFileSuffix = ".tmp";

    /// <summary>
    /// Serializer settings matching the format of the supplied data files: camelCase names, indented,
    /// dates as yyyy-MM-dd (DateOnly default). Enums are written as text by the converter declared on the enum.
    /// </summary>
    public static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        // The default newline is OS-specific; a fixed one keeps the file identical on every OS.
        NewLine = "\n",
        // Keeps Czech characters readable in the file instead of \uXXXX escapes. The "unsafe" part
        // concerns embedding JSON into HTML, which never happens with these files.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>
    /// Reads and deserializes a JSON file.
    /// </summary>
    /// <typeparam name="T">Type of the stored data.</typeparam>
    /// <param name="path">Path to the file; the file must exist.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The deserialized data; null when the file contains the JSON literal null.</returns>
    public async Task<T?> ReadAsync<T>(string path, CancellationToken ct)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var data = await JsonSerializer.DeserializeAsync<T>(stream, SerializerOptions, ct);
        return data;
    }

    /// <summary>
    /// Serializes data and atomically replaces the file with it.
    /// </summary>
    /// <typeparam name="T">Type of the stored data.</typeparam>
    /// <param name="path">Path to the target file.</param>
    /// <param name="data">Data to store.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task WriteAsync<T>(string path, T data, CancellationToken ct)
    {
        var tempPath = GetTempPath(path);

        try
        {
            await using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await JsonSerializer.SerializeAsync(stream, data, SerializerOptions, ct);

                // Without this the data could still sit in the OS cache when the rename below
                // reaches the disk, and a power failure would leave an empty or partial file.
                stream.Flush(flushToDisk: true);
            }

            // The rename replaces the original file in a single step, so even after a crash
            // the file is either the complete old version or the complete new one.
            File.Move(tempPath, path, overwrite: true);
        }
        catch
        {
            // The change was not saved; the incomplete temp file is useless.
            File.Delete(tempPath);
            throw;
        }
    }

    /// <summary>
    /// Deletes the temp file left behind when the application stopped in the middle of a write.
    /// The valid data are always in the original file, the unfinished change was never confirmed
    /// to the user as saved.
    /// </summary>
    /// <param name="path">Path to the data file (not to the temp file).</param>
    public void DeleteLeftoverTempFile(string path)
    {
        var tempPath = GetTempPath(path);

        if (!File.Exists(tempPath))
        {
            return;
        }

        logger.LogWarning("Found a leftover temp file {TempPath} from an interrupted write; deleting it.", tempPath);
        File.Delete(tempPath);
    }

    private static string GetTempPath(string path)
    {
        var tempPath = path + TempFileSuffix;
        return tempPath;
    }
}
