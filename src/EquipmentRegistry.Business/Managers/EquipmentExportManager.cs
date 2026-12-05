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
    /// <inheritdoc />
    public async Task<ExportFileDto> ExportCsvAsync(EquipmentQuery query, CancellationToken ct)
    {
        var rows = await equipmentRepository.SearchAllAsync(query, ct);

        var csv = new CsvWriter();
        csv.AddRow(
            CsvExportTexts.InventoryNumberHeader,
            CsvExportTexts.NameHeader,
            CsvExportTexts.CategoryHeader,
            CsvExportTexts.StatusHeader,
            CsvExportTexts.AssignedToHeader,
            CsvExportTexts.AssignedDateHeader,
            CsvExportTexts.PurchaseDateHeader,
            CsvExportTexts.PurchasePriceHeader,
            CsvExportTexts.WarrantyUntilHeader,
            CsvExportTexts.NoteHeader,
            CsvExportTexts.IsDeletedHeader);

        foreach (var row in rows)
        {
            var item = row.Equipment;
            csv.AddRow(
                item.InventoryNumber,
                item.Name,
                row.CategoryName,
                EnumDisplayHelper.GetStatusLabel(item.Status),
                item.AssignedTo,
                FormatDate(item.AssignedDate),
                FormatDate(item.PurchaseDate),
                MoneyHelper.FormatCzech(item.PurchasePrice),
                FormatDate(item.WarrantyUntil),
                item.Note,
                item.IsDeleted ? CsvExportTexts.Yes : CsvExportTexts.No);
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
