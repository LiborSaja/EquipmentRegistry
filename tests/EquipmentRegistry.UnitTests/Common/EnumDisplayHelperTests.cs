using EquipmentRegistry.Common.Enums;
using EquipmentRegistry.Common.Helpers;

namespace EquipmentRegistry.UnitTests.Common;

public class EnumDisplayHelperTests
{
    [Theory]
    [InlineData(EquipmentStatus.InStock, "Skladem")]
    [InlineData(EquipmentStatus.Assigned, "Přiděleno")]
    [InlineData(EquipmentStatus.InRepair, "V opravě")]
    [InlineData(EquipmentStatus.Retired, "Vyřazeno")]
    public void GetStatusLabel_Status_ReturnsCzechLabel(EquipmentStatus status, string expected)
    {
        var label = EnumDisplayHelper.GetStatusLabel(status);

        Assert.Equal(expected, label);
    }

    [Fact]
    public void GetStatusLabel_UndefinedStatus_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => EnumDisplayHelper.GetStatusLabel((EquipmentStatus)99));
    }
}
