using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Enums;
using EquipmentRegistry.Common.Results;
using EquipmentRegistry.DataAccess.Entities;
using EquipmentRegistry.UnitTests.DataAccess;

namespace EquipmentRegistry.UnitTests.Business;

public class EquipmentManagerTests
{
    [Fact]
    public async Task GetListAsync_FirstPage_ReturnsTenItemsWithCategoryNamesAndTotalCount()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.GetListAsync(new EquipmentQuery(), CancellationToken.None);

        Assert.Equal(37, result.TotalCount);
        Assert.Equal(1, result.Page);
        Assert.Equal(10, result.PageSize);
        Assert.Equal(4, result.TotalPages);
        Assert.Equal(10, result.Items.Count);
        Assert.Equal("INV-0001", result.Items[0].InventoryNumber);
        Assert.Equal("Notebook", result.Items[0].CategoryName);
        Assert.Equal("Jana Nováková", result.Items[0].AssignedTo);
    }

    [Fact]
    public async Task GetListAsync_LastPage_ReturnsRemainingItems()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.GetListAsync(new EquipmentQuery { Page = 4 }, CancellationToken.None);

        Assert.Equal(7, result.Items.Count);
        Assert.Equal("INV-0031", result.Items[0].InventoryNumber);
        Assert.Equal("INV-0040", result.Items[^1].InventoryNumber);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(int.MaxValue)]
    public async Task GetListAsync_PageBeyondLast_ReturnsNoItemsWithRealTotalCount(int page)
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.GetListAsync(new EquipmentQuery { Page = page }, CancellationToken.None);

        Assert.Empty(result.Items);
        Assert.Equal(37, result.TotalCount);
        Assert.Equal(page, result.Page);
    }

    [Fact]
    public async Task GetListAsync_InvalidPageAndPageSize_UsesFirstPageAndDefaultSize()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.GetListAsync(
            new EquipmentQuery { Page = 0, PageSize = 0 }, CancellationToken.None);

        Assert.Equal(1, result.Page);
        Assert.Equal(EquipmentLimits.DefaultPageSize, result.PageSize);
        Assert.Equal(10, result.Items.Count);
    }

    [Fact]
    public async Task GetListAsync_SortedByNameAcrossPages_ReturnsEveryRecordExactlyOnce()
    {
        using var context = await BusinessTestContext.CreateAsync();
        var inventoryNumbers = new List<string>();

        for (var page = 1; page <= 4; page++)
        {
            var query = new EquipmentQuery { Page = page, SortBy = EquipmentSortColumn.Name };
            var result = await context.EquipmentManager.GetListAsync(query, CancellationToken.None);
            inventoryNumbers.AddRange(result.Items.Select(item => item.InventoryNumber));
        }

        Assert.Equal(37, inventoryNumbers.Distinct().Count());
    }

    [Fact]
    public async Task GetByIdAsync_ExistingId_ReturnsDetail()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.GetByIdAsync(BusinessTestContext.Inv0034Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("INV-0034", result.Value.InventoryNumber);
        Assert.Equal(7, result.Value.Version);
    }

    [Fact]
    public async Task GetByIdAsync_UnknownId_ReturnsNotFound()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.GetByIdAsync(Guid.NewGuid(), CancellationToken.None);

        AssertError(result, ErrorType.NotFound, ErrorMessages.EquipmentNotFound);
    }

    [Fact]
    public async Task GetNextInventoryNumberAsync_BaseData_ReturnsHighestNumberIncludingCancelledPlusOne()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.GetNextInventoryNumberAsync(CancellationToken.None);

        // INV-0900 is the highest number in the base data set and belongs to a cancelled record.
        Assert.Equal("INV-0901", result.InventoryNumber);
    }

    [Fact]
    public async Task GetNextInventoryNumberAsync_NoRecords_ReturnsFirstNumber()
    {
        using var context = await BusinessTestContext.CreateEmptyAsync();

        var result = await context.EquipmentManager.GetNextInventoryNumberAsync(CancellationToken.None);

        Assert.Equal("INV-0001", result.InventoryNumber);
    }

    [Fact]
    public async Task GetNextInventoryNumberAsync_HighestNumberUsed_ReturnsNull()
    {
        using var context = await BusinessTestContext.CreateAsync();
        await context.EquipmentManager.CreateAsync(CreateValidRequest("INV-9999"), CancellationToken.None);

        var result = await context.EquipmentManager.GetNextInventoryNumberAsync(CancellationToken.None);

        Assert.Null(result.InventoryNumber);
    }

    [Theory]
    [InlineData("INV-99999")]
    [InlineData("inv-5000")]
    [InlineData("")]
    public async Task GetNextInventoryNumberAsync_RecordWithInvalidNumber_SkipsIt(string invalidNumber)
    {
        using var context = await BusinessTestContext.CreateAsync();
        var invalidRecord = new Equipment
        {
            InventoryNumber = invalidNumber,
            Name = "Monitor Dell P2425",
            CategoryId = BusinessTestContext.MonitorCategoryId,
            Status = EquipmentStatus.InStock,
            PurchaseDate = new DateOnly(2026, 11, 20),
            PurchasePrice = 5490.5m
        };
        await context.EquipmentRepository.AddAsync(invalidRecord, CancellationToken.None);

        var result = await context.EquipmentManager.GetNextInventoryNumberAsync(CancellationToken.None);

        Assert.Equal("INV-0901", result.InventoryNumber);
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_StoresNormalizedRecordWithVersionOne()
    {
        using var context = await BusinessTestContext.CreateAsync();
        var request = CreateValidRequest("INV-0500");
        request.InventoryNumber = "  INV-0500 ";
        request.Name = "  Nový monitor  ";
        request.Note = "   ";

        var result = await context.EquipmentManager.CreateAsync(request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value.Version);
        Assert.Equal("INV-0500", result.Value.InventoryNumber);
        Assert.Equal("Nový monitor", result.Value.Name);
        Assert.Null(result.Value.Note);
        Assert.False(result.Value.IsDeleted);
        var stored = await context.EquipmentRepository.GetByIdAsync(result.Value.Id, CancellationToken.None);
        Assert.NotNull(stored);
        Assert.Equal(BusinessTestContext.Now, stored.UpdatedAt);
    }

    [Fact]
    public async Task CreateAsync_InventoryNumberOfDeletedRecord_ReturnsValidationErrorOnInventoryNumber()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.CreateAsync(CreateValidRequest("INV-0900"), CancellationToken.None);

        AssertFieldError(result, FieldNames.InventoryNumber, ErrorMessages.InventoryNumberDuplicate);
    }

    [Fact]
    public async Task CreateAsync_UnknownCategory_ReturnsValidationErrorOnCategory()
    {
        using var context = await BusinessTestContext.CreateAsync();
        var request = CreateValidRequest("INV-0500");
        request.CategoryId = Guid.NewGuid();

        var result = await context.EquipmentManager.CreateAsync(request, CancellationToken.None);

        AssertFieldError(result, FieldNames.CategoryId, ErrorMessages.CategoryNotFound);
    }

    [Fact]
    public async Task CreateAsync_InvalidFields_ReturnsAllFieldErrorsAndStoresNothing()
    {
        using var context = await BusinessTestContext.CreateAsync();
        var request = new SaveEquipmentRequest { InventoryNumber = "INV-1", Status = EquipmentStatus.InStock, PurchasePrice = -1 };

        var result = await context.EquipmentManager.CreateAsync(request, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Contains(FieldNames.InventoryNumber, result.Error.FieldErrors.Keys);
        Assert.Contains(FieldNames.Name, result.Error.FieldErrors.Keys);
        Assert.Contains(FieldNames.CategoryId, result.Error.FieldErrors.Keys);
        Assert.Contains(FieldNames.PurchaseDate, result.Error.FieldErrors.Keys);
        Assert.Contains(FieldNames.PurchasePrice, result.Error.FieldErrors.Keys);
        Assert.Equal(40, (await context.EquipmentRepository.GetAllRecordsAsync()).Count);
    }

    [Fact]
    public async Task UpdateAsync_CurrentVersion_SavesChangesAndIncrementsVersion()
    {
        using var context = await BusinessTestContext.CreateAsync();
        var request = CreateValidRequest("INV-0033", version: 1);
        request.Name = "Monitor po úpravě";

        var result = await context.EquipmentManager.UpdateAsync(BusinessTestContext.Inv0033Id, request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(BusinessTestContext.Inv0033Id, result.Value.Id);
        Assert.Equal("Monitor po úpravě", result.Value.Name);
        Assert.Equal(2, result.Value.Version);
        Assert.False(result.Value.IsDeleted);
        var stored = await context.EquipmentRepository.GetByIdAsync(BusinessTestContext.Inv0033Id, CancellationToken.None);
        Assert.Equal(BusinessTestContext.Now, stored!.UpdatedAt);
    }

    [Fact]
    public async Task UpdateAsync_StaleVersion_ReturnsConflict()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.UpdateAsync(
            BusinessTestContext.Inv0034Id, CreateValidRequest("INV-0034", version: 1), CancellationToken.None);

        AssertError(result, ErrorType.Conflict, ErrorMessages.ConcurrencyConflict);
    }

    [Fact]
    public async Task UpdateAsync_WithoutVersion_ReturnsValidationErrorOnVersion()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.UpdateAsync(
            BusinessTestContext.Inv0033Id, CreateValidRequest("INV-0033", version: null), CancellationToken.None);

        AssertFieldError(result, FieldNames.Version, ErrorMessages.VersionRequired);
    }

    [Fact]
    public async Task UpdateAsync_DeletedRecord_ReturnsConflict()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.UpdateAsync(
            BusinessTestContext.Inv0036Id, CreateValidRequest("INV-0036", version: 1), CancellationToken.None);

        AssertError(result, ErrorType.Conflict, ErrorMessages.DeletedIsReadOnly);
    }

    [Fact]
    public async Task UpdateAsync_InventoryNumberOfAnotherRecord_ReturnsValidationErrorOnInventoryNumber()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.UpdateAsync(
            BusinessTestContext.Inv0033Id, CreateValidRequest("INV-0001", version: 1), CancellationToken.None);

        AssertFieldError(result, FieldNames.InventoryNumber, ErrorMessages.InventoryNumberDuplicate);
    }

    [Fact]
    public async Task UpdateAsync_InvalidFields_ReturnsValidationError()
    {
        using var context = await BusinessTestContext.CreateAsync();
        var request = CreateValidRequest("INV-0033", version: 1);
        request.AssignedTo = "Jana Nováková";

        var result = await context.EquipmentManager.UpdateAsync(BusinessTestContext.Inv0033Id, request, CancellationToken.None);

        AssertFieldError(result, FieldNames.AssignedTo, ErrorMessages.AssignedToMustBeEmpty);
    }

    [Fact]
    public async Task UpdateAsync_UnknownId_ReturnsNotFound()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.UpdateAsync(
            Guid.NewGuid(), CreateValidRequest("INV-0500", version: 1), CancellationToken.None);

        AssertError(result, ErrorType.NotFound, ErrorMessages.EquipmentNotFound);
    }

    [Fact]
    public async Task DeleteAsync_ActiveRecordWithCurrentVersion_SetsDeletedFlagAndTime()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.DeleteAsync(BusinessTestContext.Inv0033Id, 1, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.IsDeleted);
        Assert.Equal(BusinessTestContext.Now, result.Value.DeletedAt);
        Assert.Equal(2, result.Value.Version);
        Assert.Equal("Monitor s cenou s haléři", result.Value.Name);
    }

    [Fact]
    public async Task DeleteAsync_AssignedRecord_ReturnsConflict()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.DeleteAsync(BusinessTestContext.Inv0001Id, 1, CancellationToken.None);

        AssertError(result, ErrorType.Conflict, ErrorMessages.CannotDeleteAssigned);
    }

    [Fact]
    public async Task DeleteAsync_StaleVersion_ReturnsConflict()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.DeleteAsync(BusinessTestContext.Inv0034Id, 1, CancellationToken.None);

        AssertError(result, ErrorType.Conflict, ErrorMessages.ConcurrencyConflict);
    }

    [Fact]
    public async Task DeleteAsync_WithoutVersion_ReturnsValidationErrorOnVersion()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.DeleteAsync(BusinessTestContext.Inv0033Id, null, CancellationToken.None);

        AssertFieldError(result, FieldNames.Version, ErrorMessages.VersionRequired);
    }

    [Fact]
    public async Task DeleteAsync_AlreadyDeletedRecord_ReturnsConflict()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.DeleteAsync(BusinessTestContext.Inv0036Id, 1, CancellationToken.None);

        AssertError(result, ErrorType.Conflict, ErrorMessages.AlreadyDeleted);
    }

    [Fact]
    public async Task DeleteAsync_UnknownId_ReturnsNotFound()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.DeleteAsync(Guid.NewGuid(), 1, CancellationToken.None);

        AssertError(result, ErrorType.NotFound, ErrorMessages.EquipmentNotFound);
    }

    [Fact]
    public async Task RestoreAsync_DeletedRecord_ClearsDeletedFlagAndTime()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.RestoreAsync(BusinessTestContext.Inv0036Id, 1, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(result.Value.IsDeleted);
        Assert.Null(result.Value.DeletedAt);
        Assert.Equal(2, result.Value.Version);
        var list = await context.EquipmentManager.GetListAsync(new EquipmentQuery(), CancellationToken.None);
        Assert.Equal(38, list.TotalCount);
    }

    [Fact]
    public async Task RestoreAsync_ActiveRecord_ReturnsConflict()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.RestoreAsync(BusinessTestContext.Inv0033Id, 1, CancellationToken.None);

        AssertError(result, ErrorType.Conflict, ErrorMessages.CannotRestoreActive);
    }

    [Fact]
    public async Task RestoreAsync_StaleVersion_ReturnsConflict()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.RestoreAsync(BusinessTestContext.Inv0036Id, 5, CancellationToken.None);

        AssertError(result, ErrorType.Conflict, ErrorMessages.ConcurrencyConflict);
    }

    [Fact]
    public async Task RestoreAsync_WithoutVersion_ReturnsValidationErrorOnVersion()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.RestoreAsync(BusinessTestContext.Inv0036Id, null, CancellationToken.None);

        AssertFieldError(result, FieldNames.Version, ErrorMessages.VersionRequired);
    }

    [Fact]
    public async Task RestoreAsync_UnknownId_ReturnsNotFound()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var result = await context.EquipmentManager.RestoreAsync(Guid.NewGuid(), 1, CancellationToken.None);

        AssertError(result, ErrorType.NotFound, ErrorMessages.EquipmentNotFound);
    }

    [Fact]
    public async Task DeleteAsync_ThenRestoreWithReturnedVersion_Succeeds()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var deleted = await context.EquipmentManager.DeleteAsync(BusinessTestContext.Inv0033Id, 1, CancellationToken.None);
        var restored = await context.EquipmentManager.RestoreAsync(
            BusinessTestContext.Inv0033Id, deleted.Value!.Version, CancellationToken.None);

        Assert.True(restored.IsSuccess);
        Assert.Equal(3, restored.Value.Version);
    }

    private static SaveEquipmentRequest CreateValidRequest(string inventoryNumber, int? version = null)
    {
        var request = new SaveEquipmentRequest
        {
            InventoryNumber = inventoryNumber,
            Name = "Monitor Dell P2425",
            CategoryId = BusinessTestContext.MonitorCategoryId,
            Status = EquipmentStatus.InStock,
            PurchaseDate = new DateOnly(2026, 11, 20),
            PurchasePrice = 5490.5m,
            WarrantyUntil = new DateOnly(2029, 11, 20),
            Version = version
        };
        return request;
    }

    private static void AssertError(OperationResult<EquipmentDetailDto> result, ErrorType expectedType, string expectedMessage)
    {
        Assert.False(result.IsSuccess);
        Assert.Equal(expectedType, result.Error.Type);
        Assert.Equal(expectedMessage, result.Error.Message);
    }

    private static void AssertFieldError(OperationResult<EquipmentDetailDto> result, string expectedField, string expectedMessage)
    {
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        var messages = Assert.Contains(expectedField, result.Error.FieldErrors);
        Assert.Contains(expectedMessage, messages);
    }
}
