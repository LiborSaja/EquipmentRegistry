using EquipmentRegistry.Common.Constants;

namespace EquipmentRegistry.Business.Queries;

/// <summary>
/// Rules of the list paging: which page and page size the API accepts and how many records a page skips.
/// </summary>
public static class Paging
{
    /// <summary>
    /// Returns a valid page number: anything below 1 means the first page.
    /// </summary>
    /// <param name="page">The requested page number.</param>
    /// <returns>The page number to use.</returns>
    public static int NormalizePage(int page)
    {
        var normalizedPage = Math.Max(page, 1);
        return normalizedPage;
    }

    /// <summary>
    /// Returns a valid page size: a value below 1 means the default size, a value above the maximum is
    /// reduced to the maximum, so one request can never return the whole data set.
    /// </summary>
    /// <param name="pageSize">The requested page size.</param>
    /// <returns>The page size to use.</returns>
    public static int NormalizePageSize(int pageSize)
    {
        if (pageSize < 1)
        {
            return EquipmentLimits.DefaultPageSize;
        }

        var normalizedPageSize = Math.Min(pageSize, EquipmentLimits.MaxPageSize);
        return normalizedPageSize;
    }

    /// <summary>
    /// Returns the number of records before the page.
    /// </summary>
    /// <param name="page">A normalized page number.</param>
    /// <param name="pageSize">A normalized page size.</param>
    /// <returns>The number of records to skip.</returns>
    public static int GetSkip(int page, int pageSize)
    {
        // Computed in long, because a huge page number multiplied by the page size would overflow int.
        // Such a page lies beyond any data, so skipping int.MaxValue records gives the same empty page.
        var skip = (long)(page - 1) * pageSize;
        var limitedSkip = (int)Math.Min(skip, int.MaxValue);
        return limitedSkip;
    }
}
