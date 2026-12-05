namespace EquipmentRegistry.Common.Constants;

/// <summary>
/// Limits and formats of equipment fields and list paging, shared by the client and the server.
/// </summary>
public static class EquipmentLimits
{
    /// <summary>
    /// Pattern of a valid inventory number, e.g. INV-0042. Digits are written as [0-9] because
    /// \d in .NET also matches non-ASCII digits.
    /// </summary>
    public const string InventoryNumberPattern = "^INV-[0-9]{4}$";

    /// <summary>
    /// The highest number an inventory number can have (four digits).
    /// </summary>
    public const int MaxInventoryNumber = 9999;

    /// <summary>
    /// Maximum length of the equipment name.
    /// </summary>
    public const int NameMaxLength = 100;

    /// <summary>
    /// Maximum length of the assigned employee name.
    /// </summary>
    public const int AssignedToMaxLength = 100;

    /// <summary>
    /// Maximum length of the note.
    /// </summary>
    public const int NoteMaxLength = 1000;

    /// <summary>
    /// Maximum number of decimal places of the purchase price.
    /// </summary>
    public const int PriceMaxDecimals = 2;

    /// <summary>
    /// Number of records on one page of the list.
    /// </summary>
    public const int DefaultPageSize = 10;

    /// <summary>
    /// Largest page size the API accepts.
    /// </summary>
    public const int MaxPageSize = 100;
}
