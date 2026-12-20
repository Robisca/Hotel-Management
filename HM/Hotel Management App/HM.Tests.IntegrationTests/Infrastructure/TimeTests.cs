using FluentAssertions;
using HM.Domain.Abstractions;
using HM.Infrastructure.DateTimeProvider;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace HM.Tests.IntegrationTests.Infrastructure;

public class TimeTests
{
    private static readonly TimeZoneInfo UtcPlus2 =
        TimeZoneInfo.CreateCustomTimeZone("UTC+2", TimeSpan.FromHours(2), "UTC+2", "UTC+2");

    private static readonly TimeZoneInfo UtcMinus5 =
        TimeZoneInfo.CreateCustomTimeZone("UTC-5", TimeSpan.FromHours(-5), "UTC-5", "UTC-5");

    [Fact]
    public void NowUtc_Should_BeTheCurrentInstantInUtc()
    {
        // Arrange
        var instant = new DateTimeOffset(2026, 12, 20, 22, 30, 0, TimeSpan.Zero);
        var time = new Time(UtcPlus2, new FixedTimeProvider(instant));

        // Act
        var nowUtc = time.NowUtc;

        // Assert
        nowUtc.Should().Be(new DateTime(2026, 12, 20, 22, 30, 0));
        nowUtc.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void HotelToday_Should_BeTheNextDay_When_ItIsAlreadyPastMidnightAtTheHotel()
    {
        // Arrange: 22:30 UTC is 00:30 the next day at UTC+2.
        var time = new Time(UtcPlus2,
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 20, 22, 30, 0, TimeSpan.Zero)));

        // Act + Assert
        time.HotelToday.Should().Be(new DateOnly(2026, 12, 21));
    }

    [Fact]
    public void HotelToday_Should_BeThePreviousDay_When_ItIsNotYetMidnightAtTheHotel()
    {
        // Arrange: 03:00 UTC is 22:00 the previous day at UTC-5.
        var time = new Time(UtcMinus5,
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 21, 3, 0, 0, TimeSpan.Zero)));

        // Act + Assert
        time.HotelToday.Should().Be(new DateOnly(2026, 12, 20));
    }

    [Fact]
    public void HotelToday_Should_FollowDaylightSavingTime_When_TheZoneHasIt()
    {
        // Arrange: Romania is at UTC+3 in summer, so 21:30 UTC on Jul 20 is 00:30 on Jul 21 there.
        var bucharest = TimeZoneInfo.FindSystemTimeZoneById("Europe/Bucharest");
        var time = new Time(bucharest,
            new FixedTimeProvider(new DateTimeOffset(2026, 7, 20, 21, 30, 0, TimeSpan.Zero)));

        // Act + Assert
        time.HotelToday.Should().Be(new DateOnly(2026, 7, 21));
    }

    [Fact]
    public void App_Should_UseTheConfiguredHotelTimeZone()
    {
        // Arrange: Kiritimati is at UTC+14 all year, so for half the day or more its date is not the machine's.
        using var factory = new IntegrationTestWebAppFactory()
            .WithWebHostBuilder(builder => builder.UseSetting("Hotel:TimeZone", "Pacific/Kiritimati"));
        var expected = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(14));

        // Act
        var hotelToday = factory.Services.GetRequiredService<ITime>().HotelToday;

        // Assert
        hotelToday.Should().Be(expected);
    }

    [Fact]
    public void App_Should_FailToStart_When_TheHotelTimeZoneIsUnknown()
    {
        // Arrange
        using var factory = new IntegrationTestWebAppFactory()
            .WithWebHostBuilder(builder => builder.UseSetting("Hotel:TimeZone", "Not/A_Time_Zone"));

        // Act
        var start = () => factory.Services;

        // Assert
        start.Should().Throw<TimeZoneNotFoundException>();
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            return utcNow;
        }
    }
}
