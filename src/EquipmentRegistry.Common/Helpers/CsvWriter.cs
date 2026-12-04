using System.Text;

namespace EquipmentRegistry.Common.Helpers;

/// <summary>
/// Builds CSV text for Czech Excel: values separated by a semicolon, lines ending with CRLF,
/// UTF-8 with BOM when converted to bytes.
/// </summary>
public class CsvWriter
{
    private const char Separator = ';';
    private const string LineEnd = "\r\n";

    private readonly StringBuilder _builder = new();

    /// <summary>
    /// Appends one line; values are escaped when needed.
    /// </summary>
    /// <param name="values">Values of the line; null is written as an empty value.</param>
    public void AddRow(params string?[] values)
    {
        var escapedValues = values.Select(Escape);
        var line = string.Join(Separator, escapedValues);
        _builder.Append(line);
        _builder.Append(LineEnd);
    }

    /// <summary>
    /// Returns the CSV text built so far.
    /// </summary>
    /// <returns>The CSV text.</returns>
    public override string ToString()
    {
        var text = _builder.ToString();
        return text;
    }

    /// <summary>
    /// Returns the CSV as UTF-8 bytes starting with the BOM; without the BOM Excel would read
    /// the Czech characters in the wrong encoding.
    /// </summary>
    /// <returns>The CSV file content.</returns>
    public byte[] ToUtf8BytesWithBom()
    {
        var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        byte[] preamble = encoding.GetPreamble();
        byte[] content = encoding.GetBytes(_builder.ToString());
        byte[] bytes = [.. preamble, .. content];
        return bytes;
    }

    private static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var needsQuotes = value.Contains(Separator) || value.Contains('"') || value.Contains('\r') || value.Contains('\n');
        if (!needsQuotes)
        {
            return value;
        }

        var escaped = "\"" + value.Replace("\"", "\"\"") + "\"";
        return escaped;
    }
}
