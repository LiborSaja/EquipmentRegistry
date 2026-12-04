using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Enums;
using EquipmentRegistry.Common.Results;

namespace EquipmentRegistry.UnitTests.Business;

public class EquipmentValidatorTests
{
    [Fact]
    public async Task ValidateAsync_ValidRequest_ReturnsNull()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var error = await context.Validator.ValidateAsync(CreateValidRequest(), CancellationToken.None);

        Assert.Null(error);
    }

    [Fact]
    public async Task ValidateAsync_PurchaseDateToday_ReturnsNull()
    {
        using var context = await BusinessTestContext.CreateAsync();
        var request = CreateValidRequest();
        request.PurchaseDate = new DateOnly(2026, 12, 3);

        var error = await context.Validator.ValidateAsync(request, CancellationToken.None);

        Assert.Null(error);
    }

    [Fact]
    public async Task ValidateAsync_PurchaseDateTomorrow_ReturnsErrorOnPurchaseDate()
    {
        using var context = await BusinessTestContext.CreateAsync();
        var request = CreateValidRequest();
        request.PurchaseDate = new DateOnly(2026, 12, 4);

        var error = await context.Validator.ValidateAsync(request, CancellationToken.None);

        AssertFieldError(error, FieldNames.PurchaseDate, ErrorMessages.PurchaseDateInFuture);
    }

    [Fact]
    public async Task ValidateAsync_AfterMidnightInPragueButBeforeMidnightUtc_AcceptsPragueDateAsToday()
    {
        using var context = await BusinessTestContext.CreateAsync();
        context.TimeProvider.SetUtcNow(new DateTimeOffset(2026, 12, 3, 23, 30, 0, TimeSpan.Zero));
        var request = CreateValidRequest();
        request.PurchaseDate = new DateOnly(2026, 12, 4);

        var error = await context.Validator.ValidateAsync(request, CancellationToken.None);

        Assert.Null(error);
    }

    [Fact]
    public async Task ValidateAsync_UnknownCategory_ReturnsErrorOnCategory()
    {
        using var context = await BusinessTestContext.CreateAsync();
        var request = CreateValidRequest();
        request.CategoryId = Guid.NewGuid();

        var error = await context.Validator.ValidateAsync(request, CancellationToken.None);

        AssertFieldError(error, FieldNames.CategoryId, ErrorMessages.CategoryNotFound);
    }

    [Fact]
    public async Task ValidateAsync_MissingCategory_ReportsOnlyRequiredError()
    {
        using var context = await BusinessTestContext.CreateAsync();
        var request = CreateValidRequest();
        request.CategoryId = null;

        var error = await context.Validator.ValidateAsync(request, CancellationToken.None);

        AssertFieldError(error, FieldNames.CategoryId, ErrorMessages.CategoryRequired);
        Assert.Single(error!.FieldErrors[FieldNames.CategoryId]);
    }

    private static SaveEquipmentRequest CreateValidRequest()
    {
        var request = new SaveEquipmentRequest
        {
            InventoryNumber = "INV-0500",
            Name = "Notebook Dell Pro 14",
            CategoryId = BusinessTestContext.NotebookCategoryId,
            Status = EquipmentStatus.InStock,
            PurchaseDate = new DateOnly(2026, 11, 30),
            PurchasePrice = 28990m
        };
        return request;
    }

    private static void AssertFieldError(OperationError? error, string expectedField, string expectedMessage)
    {
        Assert.NotNull(error);
        Assert.Equal(ErrorType.Validation, error.Type);
        var messages = Assert.Contains(expectedField, error.FieldErrors);
        Assert.Contains(expectedMessage, messages);
    }
}
