namespace EquipmentRegistry.Common.Constants;

/// <summary>
/// User-facing (Czech) texts of the CSV export: column headers, yes/no values and the file name.
/// </summary>
public static class CsvExportTexts
{
    public const string InventoryNumberHeader = "Inventární číslo";
    public const string NameHeader = "Název";
    public const string CategoryHeader = "Kategorie";
    public const string StatusHeader = "Stav";
    public const string AssignedToHeader = "Přiděleno";
    public const string AssignedDateHeader = "Datum přidělení";
    public const string PurchaseDateHeader = "Datum pořízení";
    public const string PurchasePriceHeader = "Pořizovací cena";
    public const string WarrantyUntilHeader = "Záruka do";
    public const string NoteHeader = "Poznámka";
    public const string IsDeletedHeader = "Zrušeno";

    public const string Yes = "Ano";
    public const string No = "Ne";

    /// <summary>
    /// File name with the export date as the format argument, e.g. vybaveni-2026-12-03.csv.
    /// </summary>
    public const string FileNameFormat = "vybaveni-{0:yyyy-MM-dd}.csv";
}
