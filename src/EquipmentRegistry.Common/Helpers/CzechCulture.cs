using System.Globalization;

namespace EquipmentRegistry.Common.Helpers;

/// <summary>
/// The Czech culture used for sorting and formatting regardless of the culture of the machine.
/// </summary>
public static class CzechCulture
{
    /// <summary>
    /// The cs-CZ culture.
    /// </summary>
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("cs-CZ");
}
