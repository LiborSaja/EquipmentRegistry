namespace EquipmentRegistry.Common.Dto;

/// <summary>
/// Exported file returned by the Business layer; the API sends it to the browser as a download.
/// </summary>
public class ExportFileDto
{
    /// <summary>
    /// Content of the file.
    /// </summary>
    public byte[] Content { get; set; } = [];

    /// <summary>
    /// Suggested file name, e.g. vybaveni-2026-12-03.csv.
    /// </summary>
    public string FileName { get; set; } = string.Empty;
}
