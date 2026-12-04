using System.Globalization;
using EquipmentRegistry.Business.Interfaces;
using EquipmentRegistry.Business.Queries;
using EquipmentRegistry.Business.Time;
using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Helpers;
using EquipmentRegistry.DataAccess.Interfaces;

namespace EquipmentRegistry.Business.Managers;

/// <summary>
/// Exports the filtered equipment list to CSV. Uses the same filter and sorting as the list
/// (<see cref="EquipmentQueryBuilder"/>), so the file contains what the user sees, only on all pages.
/// </summary>
public class EquipmentExportManager(
    IEquipmentRepository equipmentRepository,
    ICategoryRepository categoryRepository,
    BusinessClock clock) : IEquipmentExportManager
{
    /// <inheritdoc />
    public async Task<ExportFileDto> ExportCsvAsync(EquipmentQuery query, CancellationToken ct)
    {
        var items = await equipmentRepository.GetAllAsync(ct);
        var categories = await categoryRepository.GetAllAsync(ct);
        var categoryNames = categories.ToDictionary(category => category.Id, category => category.Name);

        var matching = EquipmentQueryBuilder.Apply(items, categoryNames, query);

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

        foreach (var item in matching)
        {
            csv.AddRow(
                item.InventoryNumber,
                item.Name,
                categoryNames.GetValueOrDefault(item.CategoryId, string.Empty),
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
