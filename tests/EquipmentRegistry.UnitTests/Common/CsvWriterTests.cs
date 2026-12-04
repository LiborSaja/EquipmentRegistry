using System.Text;
using EquipmentRegistry.Common.Helpers;

namespace EquipmentRegistry.UnitTests.Common;

public class CsvWriterTests
{
    [Fact]
    public void AddRow_PlainValues_JoinsWithSemicolonAndEndsWithCrLf()
    {
        var writer = new CsvWriter();

        writer.AddRow("INV-0001", "Notebook", null);
        writer.AddRow("INV-0002", "Monitor", "Skladem");

        Assert.Equal("INV-0001;Notebook;\r\nINV-0002;Monitor;Skladem\r\n", writer.ToString());
    }

    [Theory]
    [InlineData("a;b", "\"a;b\"")]
    [InlineData("27\" monitor", "\"27\"\" monitor\"")]
    [InlineData("line1\nline2", "\"line1\nline2\"")]
    [InlineData("line1\r\nline2", "\"line1\r\nline2\"")]
    [InlineData("a,b", "a,b")]
    public void AddRow_ValueWithSpecialCharacters_EscapesValue(string value, string expected)
    {
        var writer = new CsvWriter();

        writer.AddRow(value);

        Assert.Equal(expected + "\r\n", writer.ToString());
    }

    [Fact]
    public void ToUtf8BytesWithBom_CzechText_StartsWithBomFollowedByUtf8()
    {
        var writer = new CsvWriter();
        writer.AddRow("Čtečka", "Přiděleno");

        var bytes = writer.ToUtf8BytesWithBom();

        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes[..3]);
        Assert.Equal("Čtečka;Přiděleno\r\n", Encoding.UTF8.GetString(bytes[3..]));
    }
}
