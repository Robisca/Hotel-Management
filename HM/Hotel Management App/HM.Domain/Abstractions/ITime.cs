namespace HM.Domain.Abstractions;

/// <summary>
///     Abstraction for accessing the current time.
///     Useful for testing time-dependent logic.
/// </summary>
public interface ITime
{
    /// <summary>
    ///     Gets the current UTC date and time. Use it for timestamps.
    /// </summary>
    DateTime NowUtc { get; }

    /// <summary>
    ///     Gets today's date in the hotel's time zone.
    ///     Booking dates and dates of birth are days of the hotel's calendar, so rules comparing them with "today"
    ///     must use this: around midnight the date of <see cref="NowUtc" /> is a different day.
    /// </summary>
    DateOnly HotelToday { get; }
}