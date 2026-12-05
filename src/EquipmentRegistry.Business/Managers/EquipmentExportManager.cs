using System.Globalization;
using EquipmentRegistry.Business.Interfaces;
using EquipmentRegistry.Business.Time;
using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Helpers;
using EquipmentRegistry.DataAccess.Interfaces;

namespace EquipmentRegistry.Business.Managers;

/// <summary>
/// Exports the filtered equipment list to CSV. Uses the same repository search as the list, so the file
/// contains what the user sees, only on all pages.
/// </summary>
public class EquipmentExportManager(
    IEquipmentRepository equipmentRepository,
    BusinessClock clock) : IEquipmentExportManager
{
    // One definition per column, so a header can never get out of step with its values.
    private static readonly (string Header, Func<EquipmentRow, string?> GetValue)[] Columns =
    [
        (CsvExportTexts.InventoryNumberHeader, row => row.Equipment.InventoryNumber),
        (CsvExportTexts.NameHeader, row => row.Equipment.Name),
        (CsvExportTexts.CategoryHeader, row => row.CategoryName),
        (CsvExportTexts.StatusHeader, row => EnumDisplayHelper.GetStatusLabel(row.Equipment.Status)),
        (CsvExportTexts.AssignedToHeader, row => row.Equipment.AssignedTo),
        (CsvExportTexts.AssignedDateHeader, row => FormatDate(row.Equipment.AssignedDate)),
        (CsvExportTexts.PurchaseDateHeader, row => FormatDate(row.Equipment.PurchaseDate)),
        (CsvExportTexts.PurchasePriceHeader, row => MoneyHelper.FormatCzech(row.Equipment.PurchasePrice)),
        (CsvExportTexts.WarrantyUntilHeader, row => FormatDate(row.Equipment.WarrantyUntil)),
        (CsvExportTexts.NoteHeader, row => row.Equipment.Note),
        (CsvExportTexts.IsDeletedHeader, row => row.Equipment.IsDeleted ? CsvExportTexts.Yes : CsvExportTexts.No)
    ];

    /// <inheritdoc />
    public async Task<ExportFileDto> ExportCsvAsync(EquipmentQuery query, CancellationToken ct)
    {
        var rows = await equipmentRepository.SearchAllAsync(query, ct);

        var csv = new CsvWriter();
        csv.AddRow([.. Columns.Select(column => column.Header)]);
        foreach (var row in rows)
        {
            csv.AddRow([.. Columns.Select(column => column.GetValue(row))]);
        }

        var file = new ExportFileDto
        {
            Content = csv.ToUtf8BytesWithBom(),
            FileName = string.Format(CultureInfo.InvariantCulture, CsvExportTexts.FileNameFormat, clock.GetToday())
        };
        return file;
    }

    private static string? FormatDate(DateOnly? date)
    {
        var formatted = date?.ToString(DisplayFormats.Date, CzechCulture.Culture);
        return formatted;
    }
}
