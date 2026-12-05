using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Results;
using EquipmentRegistry.Common.Validation;

namespace EquipmentRegistry.UnitTests.Common;

public class OperationResultTests
{
    [Fact]
    public void Success_Value_IsSuccessWithValue()
    {
        var result = OperationResult<string>.Success("ok");

        Assert.True(result.IsSuccess);
        Assert.Equal("ok", result.Value);
        Assert.Null(result.Error);
    }

    [Fact]
    public void Failure_Error_IsFailureWithError()
    {
        var error = OperationError.NotFound(ErrorMessages.EquipmentNotFound);

        var result = OperationResult<string>.Failure(error);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.Same(error, result.Error);
    }

    [Fact]
    public void Validation_FieldErrors_KeepsMessagesPerField()
    {
        var fieldErrors = new FieldErrors();
        fieldErrors.AddError(FieldNames.Name, ErrorMessages.NameRequired);
        fieldErrors.AddError(FieldNames.PurchasePrice, ErrorMessages.PurchasePriceRequired);

        var error = OperationError.Validation(fieldErrors);

        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Equal(ErrorMessages.ValidationFailed, error.Message);
        Assert.Equal([ErrorMessages.NameRequired], error.FieldErrors[FieldNames.Name]);
        Assert.Equal([ErrorMessages.PurchasePriceRequired], error.FieldErrors[FieldNames.PurchasePrice]);
    }

    [Fact]
    public void Validation_SingleField_ContainsOnlyThatField()
    {
        var error = OperationError.Validation(FieldNames.InventoryNumber, ErrorMessages.InventoryNumberDuplicate);

        var pair = Assert.Single(error.FieldErrors);
        Assert.Equal(FieldNames.InventoryNumber, pair.Key);
        Assert.Equal([ErrorMessages.InventoryNumberDuplicate], pair.Value);
    }

    [Fact]
    public void Conflict_Message_HasConflictTypeAndNoFieldErrors()
    {
        var error = OperationError.Conflict(ErrorMessages.ConcurrencyConflict);

        Assert.Equal(ErrorType.Conflict, error.Type);
        Assert.Equal(ErrorMessages.ConcurrencyConflict, error.Message);
        Assert.Empty(error.FieldErrors);
    }
}
