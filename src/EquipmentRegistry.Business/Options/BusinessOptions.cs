namespace EquipmentRegistry.Business.Options;

/// <summary>
/// Settings of the business rules (configuration section <c>Business</c>).
/// </summary>
public class BusinessOptions
{
    public const string SectionName = "Business";

    /// <summary>
    /// Time zone of the company, used to decide which day is "today" (e.g. for "purchase date must not
    /// be in the future") regardless of the time zone the server runs in. IANA id such as Europe/Prague.
    /// </summary>
    public string TimeZone { get; set; } = "Europe/Prague";
}
