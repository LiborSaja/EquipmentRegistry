using System.Globalization;
using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Enums;
using EquipmentRegistry.Common.Validation;

namespace EquipmentRegistry.UnitTests.Common;

public class EquipmentFieldRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 3);

    [Fact]
    public void Validate_ValidInStockRequest_ReturnsNoErrors()
    {
        var request = CreateValidRequest();

        var errors = EquipmentFieldRules.Validate(request, Today);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_ValidAssignedRequest_ReturnsNoErrors()
    {
        var request = CreateValidAssignedRequest();

        var errors = EquipmentFieldRules.Validate(request, Today);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_EmptyRequest_ReturnsRequiredErrors()
    {
        var request = new SaveEquipmentRequest();

        var errors = EquipmentFieldRules.Validate(request, Today);

        AssertSingleError(errors, FieldNames.InventoryNumber, ErrorMessages.InventoryNumberRequired);
        AssertSingleError(errors, FieldNames.Name, ErrorMessages.NameRequired);
        AssertSingleError(errors, FieldNames.CategoryId, ErrorMessages.CategoryRequired);
        AssertSingleError(errors, FieldNames.Status, ErrorMessages.StatusRequired);
        AssertSingleError(errors, FieldNames.PurchaseDate, ErrorMessages.PurchaseDateRequired);
        AssertSingleError(errors, FieldNames.PurchasePrice, ErrorMessages.PurchasePriceRequired);
        Assert.Equal(6, errors.Count);
    }

    [Theory]
    [InlineData("INV-42")]
    [InlineData("inv-0042")]
    [InlineData("INV-00420")]
    [InlineData("INV0042")]
    [InlineData("INV-00A2")]
    public void Validate_InvalidInventoryNumberFormat_ReturnsFormatError(string inventoryNumber)
    {
        var request = CreateValidRequest();
        request.InventoryNumber = inventoryNumber;

        var errors = EquipmentFieldRules.Validate(request, Today);

        AssertSingleError(errors, FieldNames.InventoryNumber, ErrorMessages.InventoryNumberInvalidFormat);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_BlankInventoryNumber_ReturnsRequiredError(string inventoryNumber)
    {
        var request = CreateValidRequest();
        request.InventoryNumber = inventoryNumber;

        var errors = EquipmentFieldRules.Validate(request, Today);

        AssertSingleError(errors, FieldNames.InventoryNumber, ErrorMessages.InventoryNumberRequired);
    }

    [Fact]
    public void Validate_InventoryNumberWithSurroundingSpaces_ReturnsNoErrors()
    {
        var request = CreateValidRequest();
        request.InventoryNumber = "  INV-0042 ";

        var errors = EquipmentFieldRules.Validate(request, Today);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_WhitespaceName_ReturnsRequiredError()
    {
        var request = CreateValidRequest();
        request.Name = "   ";

        var errors = EquipmentFieldRules.Validate(request, Today);

        AssertSingleError(errors, FieldNames.Name, ErrorMessages.NameRequired);
    }

    [Fact]
    public void Validate_NameWithMaxLength_ReturnsNoErrors()
    {
        var request = CreateValidRequest();
        request.Name = new string('a', EquipmentLimits.NameMaxLength);

        var errors = EquipmentFieldRules.Validate(request, Today);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_NameOverMaxLength_ReturnsTooLongError()
    {
        var request = CreateValidRequest();
        request.Name = new string('a', EquipmentLimits.NameMaxLength + 1);

        var errors = EquipmentFieldRules.Validate(request, Today);

        AssertSingleError(errors, FieldNames.Name, ErrorMessages.NameTooLong);
    }

    [Fact]
    public void Validate_NoteWithMaxLength_ReturnsNoErrors()
    {
        var request = CreateValidRequest();
        request.Note = new string('a', EquipmentLimits.NoteMaxLength);

        var errors = EquipmentFieldRules.Validate(request, Today);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_NoteOverMaxLength_ReturnsTooLongError()
    {
        var request = CreateValidRequest();
        request.Note = new string('a', EquipmentLimits.NoteMaxLength + 1);

        var errors = EquipmentFieldRules.Validate(request, Today);

        AssertSingleError(errors, FieldNames.Note, ErrorMessages.NoteTooLong);
    }

    [Fact]
    public void Validate_EmptyCategoryId_ReturnsRequiredError()
    {
        var request = CreateValidRequest();
        request.CategoryId = Guid.Empty;

        var errors = EquipmentFieldRules.Validate(request, Today);

        AssertSingleError(errors, FieldNames.CategoryId, ErrorMessages.CategoryRequired);
    }

    [Fact]
    public void Validate_UndefinedStatus_ReturnsInvalidError()
    {
        var request = CreateValidRequest();
        request.Status = (EquipmentStatus)99;

        var errors = EquipmentFieldRules.Validate(request, Today);

        AssertSingleError(errors, FieldNames.Status, ErrorMessages.StatusInvalid);
    }

    [Fact]
    public void Validate_PurchaseDateToday_ReturnsNoErrors()
    {
        var request = CreateValidRequest();
        request.PurchaseDate = Today;

        var errors = EquipmentFieldRules.Validate(request, Today);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_PurchaseDateTomorrow_ReturnsInFutureError()
    {
        var request = CreateValidRequest();
        request.PurchaseDate = Today.AddDays(1);
        request.WarrantyUntil = null;

        var errors = EquipmentFieldRules.Validate(request, Today);

        AssertSingleError(errors, FieldNames.PurchaseDate, ErrorMessages.PurchaseDateInFuture);
    }

    [Fact]
    public void Validate_WarrantyUntilEqualToPurchaseDate_ReturnsNoErrors()
    {
        var request = CreateValidRequest();
        request.WarrantyUntil = request.PurchaseDate;

        var errors = EquipmentFieldRules.Validate(request, Today);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_WarrantyUntilDayBeforePurchaseDate_ReturnsError()
    {
        var request = CreateValidRequest();
        request.WarrantyUntil = request.PurchaseDate!.Value.AddDays(-1);

        var errors = EquipmentFieldRules.Validate(request, Today);

        AssertSingleError(errors, FieldNames.WarrantyUntil, ErrorMessages.WarrantyUntilBeforePurchaseDate);
    }

    [Fact]
    public void Validate_MissingWarrantyUntil_ReturnsNoErrors()
    {
        var request = CreateValidRequest();
        request.WarrantyUntil = null;

        var errors = EquipmentFieldRules.Validate(request, Today);

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("4567.89")]
    [InlineData("32990")]
    [InlineData("1.230")]
    public void Validate_ValidPurchasePrice_ReturnsNoErrors(string price)
    {
        var request = CreateValidRequest();
        request.PurchasePrice = decimal.Parse(price, CultureInfo.InvariantCulture);

        var errors = EquipmentFieldRules.Validate(request, Today);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_PurchasePriceWithThreeDecimals_ReturnsTooManyDecimalsError()
    {
        var request = CreateValidRequest();
        request.PurchasePrice = 1.234m;

        var errors = EquipmentFieldRules.Validate(request, Today);

        AssertSingleError(errors, FieldNames.PurchasePrice, ErrorMessages.PurchasePriceTooManyDecimals);
    }

    [Fact]
    public void Validate_NegativePurchasePrice_ReturnsNegativeError()
    {
        var request = CreateValidRequest();
        request.PurchasePrice = -0.01m;

        var errors = EquipmentFieldRules.Validate(request, Today);

        AssertSingleError(errors, FieldNames.PurchasePrice, ErrorMessages.PurchasePriceNegative);
    }

    [Fact]
    public void Validate_AssignedWithoutEmployeeAndDate_ReturnsRequiredErrors()
    {
        var request = CreateValidRequest();
        request.Status = EquipmentStatus.Assigned;

        var errors = EquipmentFieldRules.Validate(request, Today);

        AssertSingleError(errors, FieldNames.AssignedTo, ErrorMessages.AssignedToRequired);
        AssertSingleError(errors, FieldNames.AssignedDate, ErrorMessages.AssignedDateRequired);
        Assert.Equal(2, errors.Count);
    }

    [Fact]
    public void Validate_AssignedWithWhitespaceEmployee_ReturnsRequiredError()
    {
        var request = CreateValidAssignedRequest();
        request.AssignedTo = "   ";

        var errors = EquipmentFieldRules.Validate(request, Today);

        AssertSingleError(errors, FieldNames.AssignedTo, ErrorMessages.AssignedToRequired);
    }

    [Fact]
    public void Validate_AssignedToWithMaxLength_ReturnsNoErrors()
    {
        var request = CreateValidAssignedRequest();
        request.AssignedTo = new string('a', EquipmentLimits.AssignedToMaxLength);

        var errors = EquipmentFieldRules.Validate(request, Today);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_AssignedToOverMaxLength_ReturnsTooLongError()
    {
        var request = CreateValidAssignedRequest();
        request.AssignedTo = new string('a', EquipmentLimits.AssignedToMaxLength + 1);

        var errors = EquipmentFieldRules.Validate(request, Today);

        AssertSingleError(errors, FieldNames.AssignedTo, ErrorMessages.AssignedToTooLong);
    }

    [Fact]
    public void Validate_AssignedDateEqualToPurchaseDate_ReturnsNoErrors()
    {
        var request = CreateValidAssignedRequest();
        request.AssignedDate = request.PurchaseDate;

        var errors = EquipmentFieldRules.Validate(request, Today);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_AssignedDateToday_ReturnsNoErrors()
    {
        var request = CreateValidAssignedRequest();
        request.AssignedDate = Today;

        var errors = EquipmentFieldRules.Validate(request, Today);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_AssignedDateBeforePurchaseDate_ReturnsError()
    {
        var request = CreateValidAssignedRequest();
        request.AssignedDate = request.PurchaseDate!.Value.AddDays(-1);

        var errors = EquipmentFieldRules.Validate(request, Today);

        AssertSingleError(errors, FieldNames.AssignedDate, ErrorMessages.AssignedDateBeforePurchaseDate);
    }

    [Fact]
    public void Validate_AssignedDateTomorrow_ReturnsInFutureError()
    {
        var request = CreateValidAssignedRequest();
        request.AssignedDate = Today.AddDays(1);

        var errors = EquipmentFieldRules.Validate(request, Today);

        AssertSingleError(errors, FieldNames.AssignedDate, ErrorMessages.AssignedDateInFuture);
    }

    [Theory]
    [InlineData(EquipmentStatus.InStock)]
    [InlineData(EquipmentStatus.InRepair)]
    [InlineData(EquipmentStatus.Retired)]
    public void Validate_NotAssignedWithAssignmentFields_ReturnsMustBeEmptyErrors(EquipmentStatus status)
    {
        var request = CreateValidAssignedRequest();
        request.Status = status;

        var errors = EquipmentFieldRules.Validate(request, Today);

        AssertSingleError(errors, FieldNames.AssignedTo, ErrorMessages.AssignedToMustBeEmpty);
        AssertSingleError(errors, FieldNames.AssignedDate, ErrorMessages.AssignedDateMustBeEmpty);
        Assert.Equal(2, errors.Count);
    }

    [Fact]
    public void Validate_InStockWithAssignedToOnly_ReturnsMustBeEmptyError()
    {
        var request = CreateValidRequest();
        request.AssignedTo = "Jana Nováková";

        var errors = EquipmentFieldRules.Validate(request, Today);

        AssertSingleError(errors, FieldNames.AssignedTo, ErrorMessages.AssignedToMustBeEmpty);
    }

    private static SaveEquipmentRequest CreateValidRequest()
    {
        var request = new SaveEquipmentRequest
        {
            InventoryNumber = "INV-0042",
            Name = "Lenovo ThinkPad T14",
            CategoryId = Guid.NewGuid(),
            Status = EquipmentStatus.InStock,
            PurchaseDate = new DateOnly(2026, 1, 15),
            PurchasePrice = 32990m,
            WarrantyUntil = new DateOnly(2029, 1, 15),
            Note = "Včetně nabíječky."
        };
        return request;
    }

    private static SaveEquipmentRequest CreateValidAssignedRequest()
    {
        var request = CreateValidRequest();
        request.Status = EquipmentStatus.Assigned;
        request.AssignedTo = "Jana Nováková";
        request.AssignedDate = new DateOnly(2026, 2, 1);
        return request;
    }

    private static void AssertSingleError(Dictionary<string, List<string>> errors, string field, string expectedMessage)
    {
        Assert.True(errors.ContainsKey(field), $"Expected an error for field '{field}'.");
        var message = Assert.Single(errors[field]);
        Assert.Equal(expectedMessage, message);
    }
}
