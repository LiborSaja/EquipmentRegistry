using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Enums;

namespace EquipmentRegistry.UnitTests.Common;

public class EquipmentQueryTests
{
    [Fact]
    public void ToQueryString_DefaultQuery_SendsPagingAndSortDirectionOnly()
    {
        var queryString = new EquipmentQuery().ToQueryString();

        Assert.Equal("page=1&pageSize=10&sortDir=Ascending", queryString);
    }

    [Fact]
    public void ToQueryString_AllValuesSet_SendsCamelCaseParametersWithEscapedSearch()
    {
        var categoryId = Guid.Parse("6f1f6d0c-1b1e-4c55-9a0a-000000000002");
        var query = new EquipmentQuery
        {
            Page = 3,
            Search = "  čtečka & co ",
            CategoryId = categoryId,
            Status = EquipmentStatus.InRepair,
            IncludeDeleted = true,
            SortBy = EquipmentSortColumn.Name,
            SortDir = SortDirection.Descending
        };

        var queryString = query.ToQueryString();

        Assert.Equal(
            $"page=3&pageSize=10&search=%C4%8Dte%C4%8Dka%20%26%20co&categoryId={categoryId}&status=InRepair"
                + "&includeDeleted=true&sortBy=Name&sortDir=Descending",
            queryString);
    }

    [Fact]
    public void ToFilterQueryString_PagedQuery_LeavesOutPaging()
    {
        var query = new EquipmentQuery { Page = 5, Status = EquipmentStatus.Assigned };

        var queryString = query.ToFilterQueryString();

        Assert.Equal("status=Assigned&sortDir=Ascending", queryString);
    }
}
