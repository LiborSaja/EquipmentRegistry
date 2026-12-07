namespace EquipmentRegistry.Common.Constants;

/// <summary>
/// User-facing (Czech) error messages, kept in one place for the client and the server.
/// </summary>
public static class ErrorMessages
{
    // General
    public const string ValidationFailed = "Zadaná data nejsou platná.";
    public const string UnexpectedError = "Došlo k neočekávané chybě. Zkuste to prosím znovu.";

    // Field validation (shown at the field)
    public const string InventoryNumberRequired = "Inventární číslo je povinné.";
    public const string InventoryNumberInvalidFormat = "Inventární číslo musí být ve formátu INV-0000 (např. INV-0042).";
    public const string InventoryNumberDuplicate = "Záznam s tímto inventárním číslem již existuje (může být i mezi zrušenými).";
    public const string NameRequired = "Název je povinný.";
    public static readonly string NameTooLong = $"Název může mít nejvýše {EquipmentLimits.NameMaxLength} znaků.";
    public const string CategoryRequired = "Kategorie je povinná.";
    public const string CategoryNotFound = "Vybraná kategorie neexistuje.";
    public const string StatusRequired = "Stav je povinný.";
    public const string StatusInvalid = "Zvolený stav není platný.";
    public const string AssignedToRequired = "U přiděleného vybavení je jméno zaměstnance povinné.";
    public static readonly string AssignedToTooLong = $"Jméno zaměstnance může mít nejvýše {EquipmentLimits.AssignedToMaxLength} znaků.";
    public const string AssignedToMustBeEmpty = "Jméno zaměstnance lze vyplnit jen u stavu Přiděleno.";
    public const string AssignedDateRequired = "U přiděleného vybavení je datum přidělení povinné.";
    public const string AssignedDateMustBeEmpty = "Datum přidělení lze vyplnit jen u stavu Přiděleno.";
    public const string AssignedDateInFuture = "Datum přidělení nesmí být v budoucnosti.";
    public const string AssignedDateBeforePurchaseDate = "Datum přidělení nesmí být dříve než datum pořízení.";
    public const string DateInvalid = "Zadejte platné datum.";
    public const string PurchaseDateRequired = "Datum pořízení je povinné.";
    public const string PurchaseDateInFuture = "Datum pořízení nesmí být v budoucnosti.";
    public const string WarrantyUntilBeforePurchaseDate = "Záruka do nesmí být dříve než datum pořízení.";
    public const string PurchasePriceRequired = "Pořizovací cena je povinná.";
    public const string PurchasePriceNotNumber = "Pořizovací cena musí být číslo.";
    public const string PurchasePriceNegative = "Pořizovací cena nesmí být záporná.";
    public static readonly string PurchasePriceTooManyDecimals = $"Pořizovací cena může mít nejvýše {EquipmentLimits.PriceMaxDecimals} desetinná místa.";
    public static readonly string NoteTooLong = $"Poznámka může mít nejvýše {EquipmentLimits.NoteMaxLength} znaků.";

    // Record operations (missing version, not found, concurrent change, cancel and restore)
    public const string VersionRequired = "Chybí verze záznamu. Načtěte prosím záznam znovu.";
    public const string EquipmentNotFound = "Záznam nebyl nalezen.";
    public const string ConcurrencyConflict = "Záznam mezitím upravil někdo jiný. Načtěte prosím aktuální data.";
    public const string CannotDeleteAssigned = "Přidělené vybavení nelze zrušit. Nejdříve změňte jeho stav.";
    public const string AlreadyDeleted = "Záznam je již zrušený.";
    public const string DeletedIsReadOnly = "Zrušený záznam nelze upravit. Nejprve ho obnovte.";
    public const string CannotRestoreActive = "Obnovit lze jen zrušený záznam.";
}
