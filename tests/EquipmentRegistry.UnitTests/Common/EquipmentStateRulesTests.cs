using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Enums;
using EquipmentRegistry.Common.Validation;

namespace EquipmentRegistry.UnitTests.Common;

public class EquipmentStateRulesTests
{
    [Theory]
    [InlineData(EquipmentStatus.InStock)]
    [InlineData(EquipmentStatus.InRepair)]
    [InlineData(EquipmentStatus.Retired)]
    public void GetDeleteBlocker_ActiveNotAssigned_ReturnsNull(EquipmentStatus status)
    {
        Assert.Null(EquipmentStateRules.GetDeleteBlocker(status, isDeleted: false));
    }

    [Fact]
    public void GetDeleteBlocker_Assigned_ReturnsCannotDeleteAssigned()
    {
        var blocker = EquipmentStateRules.GetDeleteBlocker(EquipmentStatus.Assigned, isDeleted: false);

        Assert.Equal(ErrorMessages.CannotDeleteAssigned, blocker);
    }

    [Fact]
    public void GetDeleteBlocker_AlreadyDeleted_ReturnsAlreadyDeleted()
    {
        var blocker = EquipmentStateRules.GetDeleteBlocker(EquipmentStatus.Assigned, isDeleted: true);

        Assert.Equal(ErrorMessages.AlreadyDeleted, blocker);
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(true, ErrorMessages.DeletedIsReadOnly)]
    public void GetEditBlocker_DeletedState_ReturnsExpectedBlocker(bool isDeleted, string? expected)
    {
        Assert.Equal(expected, EquipmentStateRules.GetEditBlocker(isDeleted));
    }

    [Theory]
    [InlineData(true, null)]
    [InlineData(false, ErrorMessages.CannotRestoreActive)]
    public void GetRestoreBlocker_DeletedState_ReturnsExpectedBlocker(bool isDeleted, string? expected)
    {
        Assert.Equal(expected, EquipmentStateRules.GetRestoreBlocker(isDeleted));
    }
}
