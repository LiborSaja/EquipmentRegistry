using EquipmentRegistry.Common.Dto;

namespace EquipmentRegistry.UnitTests.Common;

public class PagedResultTests
{
    [Theory]
    [InlineData(949, 10, 95)]
    [InlineData(37, 10, 4)]
    [InlineData(30, 10, 3)]
    [InlineData(0, 10, 0)]
    [InlineData(5, 0, 0)]
    public void TotalPages_CountAndPageSize_ReturnsRoundedUpPageCount(int totalCount, int pageSize, int expected)
    {
        var result = new PagedResult<string> { TotalCount = totalCount, PageSize = pageSize, Page = 1 };

        Assert.Equal(expected, result.TotalPages);
    }
}
