using System.ComponentModel.DataAnnotations;

namespace EquipmentRegistry.DataAccess.Options;

/// <summary>
/// Settings of the JSON file storage (configuration section <c>Storage</c>).
/// </summary>
public class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>
    /// Directory with equipment.json and categories.json. A relative path is resolved against the
    /// application's content root, not against the current working directory.
    /// </summary>
    [Required]
    public string DataDirectory { get; set; } = "data";
}
