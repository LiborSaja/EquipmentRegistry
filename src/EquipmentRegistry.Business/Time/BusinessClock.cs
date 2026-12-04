using EquipmentRegistry.Business.Options;
using Microsoft.Extensions.Options;

namespace EquipmentRegistry.Business.Time;

/// <summary>
/// Current date and time for the business rules. "Today" is computed in the company time zone,
/// so a server running in UTC does not treat the first hours after midnight as the previous day.
/// The time comes from <see cref="TimeProvider"/>, so tests can set an exact moment.
/// </summary>
public class BusinessClock(TimeProvider timeProvider, IOptions<BusinessOptions> options)
{
    private readonly TimeZoneInfo _timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone);

    /// <summary>
    /// Returns today's date in the company time zone.
    /// </summary>
    /// <returns>Today's date.</returns>
    public DateOnly GetToday()
    {
        var companyTime = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), _timeZone);
        var today = DateOnly.FromDateTime(companyTime.DateTime);
        return today;
    }

    /// <summary>
    /// Returns the current moment in UTC, used for stored timestamps such as the cancellation time.
    /// </summary>
    /// <returns>The current moment.</returns>
    public DateTimeOffset GetNow()
    {
        var now = timeProvider.GetUtcNow();
        return now;
    }
}
