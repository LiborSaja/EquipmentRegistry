using Microsoft.Extensions.Time.Testing;

namespace EquipmentRegistry.UnitTests.Business;

public class BusinessClockTests
{
    [Theory]
    [InlineData(10, 0, 3)]
    [InlineData(22, 59, 3)]
    [InlineData(23, 0, 4)]
    [InlineData(23, 30, 4)]
    public void GetToday_UtcTimeOnDecemberThird_ReturnsDateInPrague(int hour, int minute, int expectedDay)
    {
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 12, 3, hour, minute, 0, TimeSpan.Zero));
        var clock = BusinessTestContext.CreateClock(timeProvider);

        var today = clock.GetToday();

        Assert.Equal(new DateOnly(2026, 12, expectedDay), today);
    }

    [Fact]
    public void GetToday_SummerTime_UsesDaylightSavingOffset()
    {
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 7, 1, 22, 30, 0, TimeSpan.Zero));
        var clock = BusinessTestContext.CreateClock(timeProvider);

        var today = clock.GetToday();

        Assert.Equal(new DateOnly(2026, 7, 2), today);
    }

    [Fact]
    public void GetNow_ReturnsCurrentUtcTime()
    {
        var timeProvider = new FakeTimeProvider(BusinessTestContext.Now);
        var clock = BusinessTestContext.CreateClock(timeProvider);

        var now = clock.GetNow();

        Assert.Equal(BusinessTestContext.Now, now);
        Assert.Equal(TimeSpan.Zero, now.Offset);
    }
}
