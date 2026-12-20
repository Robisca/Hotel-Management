using FluentAssertions;
using HM.Domain.Bookings;
using HM.Domain.Bookings.Entities;
using HM.Domain.Bookings.Events;
using HM.Domain.Bookings.Value_Objects;
using HM.Domain.Shared;
using Xunit;

namespace HM.Tests.UnitTests.Domain.Bookings.Entities;

public class BookingTests
{
    private static readonly Guid RoomId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();

    private static readonly DateTime UtcNow = DateTime.UtcNow;

    // These tests put the hotel in UTC: its date is the date of UtcNow.
    private static readonly DateOnly Today = DateOnly.FromDateTime(UtcNow);

    private static readonly DateRange Duration = DateRange.Create(
        DateOnly.FromDateTime(UtcNow),
        DateOnly.FromDateTime(UtcNow.AddDays(1))).Value;

    private static readonly Money Price = new(100, Currency.Usd);

    [Fact]
    public void Reserve_Should_SetStatusToReserved_When_BookingIsCreated()
    {
        // Act
        var booking = Booking.Reserve(RoomId, UserId, Duration, UtcNow, Today, Price).Value;

        // Assert
        booking.Status.Should().Be(BookingStatus.Reserved);
        booking.ReservedOnUtc.Should().Be(UtcNow);
        booking.UserId.Should().Be(UserId);
        booking.RoomId.Should().Be(RoomId);
        booking.Duration.Should().Be(Duration);
        booking.Price.Should().Be(Price);
    }

    [Fact]
    public void Reserve_Should_ReturnFailure_When_StayStartsInThePast()
    {
        // Arrange
        var yesterday = DateOnly.FromDateTime(UtcNow.AddDays(-1));
        var duration = DateRange.Create(yesterday, yesterday.AddDays(2)).Value;

        // Act
        var result = Booking.Reserve(RoomId, UserId, duration, UtcNow, Today, Price);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(BookingErrors.CanNotBookInThePast);
    }

    [Fact]
    public void Reserve_Should_ReturnSuccess_When_StayStartsToday()
    {
        // Arrange
        var today = DateOnly.FromDateTime(UtcNow);
        var duration = DateRange.Create(today, today.AddDays(1)).Value;

        // Act
        var result = Booking.Reserve(RoomId, UserId, duration, UtcNow, Today, Price);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Duration.Should().Be(duration);
    }

    [Fact]
    public void Reserve_Should_ReturnFailure_When_StayStartedYesterdayInTheHotel_EvenIfItIsTodayInUtc()
    {
        // Arrange: a hotel at UTC+2, at 00:30 on Dec 21 (its time), which is still Dec 20 in UTC.
        var utcNow = new DateTime(2026, 12, 20, 22, 30, 0, DateTimeKind.Utc);
        var hotelToday = new DateOnly(2026, 12, 21);
        var startingDec20 = DateRange.Create(new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 22)).Value;

        // Act
        var result = Booking.Reserve(RoomId, UserId, startingDec20, utcNow, hotelToday, Price);

        // Assert
        result.Error.Should().Be(BookingErrors.CanNotBookInThePast);
    }

    [Fact]
    public void Reserve_Should_ReturnSuccess_When_StayStartsTodayInTheHotel_EvenIfItIsTomorrowInUtc()
    {
        // Arrange: a hotel at UTC-5, at 22:00 on Dec 20 (its time), which is already Dec 21 in UTC.
        var utcNow = new DateTime(2026, 12, 21, 3, 0, 0, DateTimeKind.Utc);
        var hotelToday = new DateOnly(2026, 12, 20);
        var startingDec20 = DateRange.Create(new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 21)).Value;

        // Act
        var result = Booking.Reserve(RoomId, UserId, startingDec20, utcNow, hotelToday, Price);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.ReservedOnUtc.Should().Be(utcNow);
    }

    [Fact]
    public void Reserve_Should_RaiseBookingReservedDomainEvent()
    {
        // Act
        var booking = Booking.Reserve(RoomId, UserId, Duration, UtcNow, Today, Price).Value;

        // Assert
        booking.GetDomainEvents().Should().ContainSingle()
            .Which.Should().BeOfType<BookingReservedDomainEvent>();
    }

    [Fact]
    public void CheckIn_Should_ReturnFailure_When_StatusIsNotReserved()
    {
        // Arrange
        var booking = Booking.Reserve(RoomId, UserId, Duration, UtcNow, Today, Price).Value;
        booking.CheckIn(UtcNow, Today); // Transitions to CheckedIn

        // Act
        var result = booking.CheckIn(UtcNow, Today);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(BookingErrors.NotReserved);
    }

    [Fact]
    public void CheckIn_Should_SetStatusToCheckedIn_When_StatusIsReserved()
    {
        // Arrange
        var booking = Booking.Reserve(RoomId, UserId, Duration, UtcNow, Today, Price).Value;

        // Act
        var result = booking.CheckIn(UtcNow, Today);

        // Assert
        result.IsSuccess.Should().BeTrue();
        booking.Status.Should().Be(BookingStatus.CheckedIn);
        booking.CheckedInOnUtc.Should().Be(UtcNow);
    }

    [Fact]
    public void CheckIn_Should_ReturnFailure_When_StayStartsNextWeek()
    {
        // Arrange
        var nextWeek = DateOnly.FromDateTime(UtcNow).AddDays(7);
        var booking = Booking.Reserve(RoomId, UserId, DateRange.Create(nextWeek, nextWeek.AddDays(2)).Value,
            UtcNow, Today, Price).Value;
        booking.ClearDomainEvents();

        // Act
        var result = booking.CheckIn(UtcNow, Today);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(BookingErrors.CheckInBeforeStart);
        booking.Status.Should().Be(BookingStatus.Reserved);
        booking.CheckedInOnUtc.Should().BeNull();
        booking.GetDomainEvents().Should().BeEmpty();
    }

    [Fact]
    public void CheckIn_Should_ReturnFailure_When_HotelDateIsTheDayBeforeTheStart()
    {
        // Arrange
        var booking = Booking.Reserve(RoomId, UserId, DateRange.Create(Today.AddDays(1), Today.AddDays(2)).Value,
            UtcNow, Today, Price).Value;

        // Act
        var result = booking.CheckIn(UtcNow, Today);

        // Assert
        result.Error.Should().Be(BookingErrors.CheckInBeforeStart);
    }

    [Fact]
    public void CheckIn_Should_Succeed_When_HotelDateIsTheStartDate_EvenIfTheUtcDateIsTheDayBefore()
    {
        // Arrange: a hotel at UTC+2, at 00:30 on Dec 21 (its time), which is still Dec 20 in UTC.
        var start = new DateOnly(2026, 12, 21);
        var booking = Booking.Reserve(RoomId, UserId, DateRange.Create(start, start.AddDays(2)).Value,
            new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc), new DateOnly(2026, 12, 1), Price).Value;
        var checkInUtc = new DateTime(2026, 12, 20, 22, 30, 0, DateTimeKind.Utc);

        // Act
        var result = booking.CheckIn(checkInUtc, start);

        // Assert
        result.IsSuccess.Should().BeTrue();
        booking.CheckedInOnUtc.Should().Be(checkInUtc);
    }

    [Fact]
    public void CheckIn_Should_RaiseBookingCheckedInDomainEvent()
    {
        // Arrange
        var booking = Booking.Reserve(RoomId, UserId, Duration, UtcNow, Today, Price).Value;

        // Act
        booking.CheckIn(UtcNow, Today);

        // Assert
        booking.GetDomainEvents().Should().ContainSingle(e => e is BookingCheckedInDomainEvent);
    }

    [Fact]
    public void CheckOut_Should_ReturnFailure_When_StatusIsNotCheckedIn()
    {
        // Arrange
        var booking = Booking.Reserve(RoomId, UserId, Duration, UtcNow, Today, Price).Value;
        // Status is Reserved, not CheckedIn

        // Act
        var result = booking.CheckOut(UtcNow);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(BookingErrors.NotCheckedIn);
    }

    [Fact]
    public void CheckOut_Should_SetStatusToCompleted_When_StatusIsCheckedIn()
    {
        // Arrange
        var booking = Booking.Reserve(RoomId, UserId, Duration, UtcNow, Today, Price).Value;
        booking.CheckIn(UtcNow, Today);

        // Act
        var result = booking.CheckOut(UtcNow);

        // Assert
        result.IsSuccess.Should().BeTrue();
        booking.Status.Should().Be(BookingStatus.Completed);
        booking.CompletedOnUtc.Should().Be(UtcNow);
    }

    [Fact]
    public void CheckOut_Should_RaiseBookingCheckedOutDomainEvent()
    {
        // Arrange
        var booking = Booking.Reserve(RoomId, UserId, Duration, UtcNow, Today, Price).Value;
        booking.CheckIn(UtcNow, Today);
        booking.ClearDomainEvents(); // Clear previous events

        // Act
        booking.CheckOut(UtcNow);

        // Assert
        booking.GetDomainEvents().Should().ContainSingle(e => e is BookingCheckedOutDomainEvent);
    }

    [Fact]
    public void Cancel_Should_ReturnFailure_When_StatusIsNotReserved()
    {
        // Arrange
        var booking = Booking.Reserve(RoomId, UserId, Duration, UtcNow, Today, Price).Value;
        booking.CheckIn(UtcNow, Today); // Status is CheckedIn

        // Act
        var result = booking.Cancel(UtcNow);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(BookingErrors.AlreadyStarted);
    }

    [Fact]
    public void Cancel_Should_SetStatusToCancelled_When_StatusIsReserved()
    {
        // Arrange
        var booking = Booking.Reserve(RoomId, UserId, Duration, UtcNow, Today, Price).Value;

        // Act
        var result = booking.Cancel(UtcNow);

        // Assert
        result.IsSuccess.Should().BeTrue();
        booking.Status.Should().Be(BookingStatus.Cancelled);
        booking.CancelledOnUtc.Should().Be(UtcNow);
    }

    [Fact]
    public void Cancel_Should_RaiseBookingCancelledDomainEvent()
    {
        // Arrange
        var booking = Booking.Reserve(RoomId, UserId, Duration, UtcNow, Today, Price).Value;

        // Act
        booking.Cancel(UtcNow);

        // Assert
        booking.GetDomainEvents().Should().ContainSingle(e => e is BookingCanceledDomainEvent);
    }
}