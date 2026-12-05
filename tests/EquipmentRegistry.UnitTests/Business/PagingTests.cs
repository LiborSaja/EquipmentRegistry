using EquipmentRegistry.Business.Queries;
using EquipmentRegistry.Common.Constants;

namespace EquipmentRegistry.UnitTests.Business;

public class PagingTests
{
    [Theory]
    [InlineData(1, 1)]
    [InlineData(4, 4)]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    public void NormalizePage_Value_ReturnsValidPage(int page, int expected)
    {
        var result = Paging.NormalizePage(page);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(10, 10)]
    [InlineData(1, 1)]
    [InlineData(EquipmentLimits.MaxPageSize, EquipmentLimits.MaxPageSize)]
    [InlineData(0, EquipmentLimits.DefaultPageSize)]
    [InlineData(-1, EquipmentLimits.DefaultPageSize)]
    [InlineData(1000, EquipmentLimits.MaxPageSize)]
    public void NormalizePageSize_Value_ReturnsValidPageSize(int pageSize, int expected)
    {
        var result = Paging.NormalizePageSize(pageSize);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(1, 10, 0)]
    [InlineData(3, 10, 20)]
    [InlineData(int.MaxValue, 100, int.MaxValue)]
    public void GetSkip_PageAndSize_ReturnsRecordsBeforeThePage(int page, int pageSize, int expected)
    {
        var result = Paging.GetSkip(page, pageSize);

        Assert.Equal(expected, result);
    }
}
