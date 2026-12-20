using HM.Domain.Abstractions;

namespace HM.Infrastructure.DateTimeProvider;

/// <summary>
///     The application's clock: UTC for timestamps, and the hotel's time zone for "today".
/// </summary>
public class Time : ITime
{
    private readonly TimeZoneInfo _hotelTimeZone;
    private readonly TimeProvider _timeProvider;

    /// <param name="hotelTimeZone">The time zone of the hotel, which defines its calendar days.</param>
    /// <param name="timeProvider">The source of the current instant (<see cref="TimeProvider.System" />).</param>
    public Time(TimeZoneInfo hotelTimeZone, TimeProvider timeProvider)
    {
        _hotelTimeZone = hotelTimeZone;
        _timeProvider = timeProvider;
    }

    public DateTime NowUtc => _timeProvider.GetUtcNow().UtcDateTime;

    public DateOnly HotelToday =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), _hotelTimeZone).DateTime);
}
