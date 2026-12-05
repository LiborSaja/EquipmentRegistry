using System.Text.Json;
using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Validation;

namespace EquipmentRegistry.UnitTests.Common;

public class FieldErrorsTests
{
    [Fact]
    public void AddError_SameFieldTwice_KeepsBothMessagesInOrder()
    {
        var errors = new FieldErrors();

        errors.AddError(FieldNames.AssignedDate, ErrorMessages.AssignedDateInFuture);
        errors.AddError(FieldNames.AssignedDate, ErrorMessages.AssignedDateBeforePurchaseDate);

        var pair = Assert.Single(errors);
        Assert.Equal(FieldNames.AssignedDate, pair.Key);
        Assert.Equal([ErrorMessages.AssignedDateInFuture, ErrorMessages.AssignedDateBeforePurchaseDate], pair.Value);
    }

    // The client reads the "errors" object of ValidationProblemDetails directly into this type.
    [Fact]
    public void Deserialize_ValidationProblemErrors_ReadsMessagesPerField()
    {
        var json = """{ "name": ["Název je povinný."], "version": ["Chybí verze."] }""";

        var errors = JsonSerializer.Deserialize<FieldErrors>(json, JsonSerializerOptions.Web);

        Assert.NotNull(errors);
        Assert.Equal(["Název je povinný."], errors[FieldNames.Name]);
        Assert.Equal(["Chybí verze."], errors[FieldNames.Version]);
    }
}
