using EquipmentRegistry.Common.Dto;

namespace EquipmentRegistry.Business.Interfaces;

/// <summary>
/// Export of the equipment list to CSV.
/// </summary>
public interface IEquipmentExportManager
{
    /// <summary>
    /// Exports all records matching the filter in the order of the list (all pages) to a CSV file
    /// for Czech Excel: semicolon separator, UTF-8 with BOM, Czech dates, status labels and decimal comma.
    /// </summary>
    /// <param name="query">Filter and sorting of the list; paging is ignored.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The CSV file and its name containing today's date.</returns>
    Task<ExportFileDto> ExportCsvAsync(EquipmentQuery query, CancellationToken ct);
}
