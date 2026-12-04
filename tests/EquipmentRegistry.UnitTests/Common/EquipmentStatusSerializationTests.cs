using System.Text.Json;
using EquipmentRegistry.Common.Enums;

namespace EquipmentRegistry.UnitTests.Common;

public class EquipmentStatusSerializationTests
{
    [Fact]
    public void Serialize_Status_WritesName()
    {
        var json = JsonSerializer.Serialize(EquipmentStatus.InRepair);

        Assert.Equal("\"InRepair\"", json);
    }

    [Fact]
    public void Deserialize_Name_ReadsStatus()
    {
        var status = JsonSerializer.Deserialize<EquipmentStatus>("\"Assigned\"");

        Assert.Equal(EquipmentStatus.Assigned, status);
    }
}
