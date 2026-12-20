using FluentAssertions;
using HM.Application.Bookings.AddBooking;
using HM.Application.Bookings.CheckInGuest;
using HM.Application.Rooms.AddRoom;
using HM.Application.Rooms.FinishMaintenance;
using HM.Application.Users.AddUser;
using HM.Domain.Bookings;
using HM.Domain.Bookings.Value_Objects;
using HM.Domain.Rooms.Value_Objects;
using HM.Domain.Shared;
using HM.Tests.IntegrationTests.Extensions;
using HM.Tests.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace HM.Tests.IntegrationTests.Application.Bookings;

public class CheckInGuestTests : BaseIntegrationTest
{
    public CheckInGuestTests(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Should_CheckIn_WhenBookingExistsAndStatusIsConfirmed()
    {
        // Arrange
        var addRoomCommand = new AddRoomCommand(
            RoomType.Single,
            new RoomLocation(4, 401),
            new List<Feature>(),
            new Money(100, Currency.Usd));
        await Sender.Send(addRoomCommand);
        var room = await DbContext.Rooms.FirstAsync();

        var addUserCommand = new AddUserCommand(
            "Bob",
            "Builder",
            "555555555",
            "+1",
            "bob@test.com",
            new DateOnly(1980, 1, 1));
        var userResult = await Sender.Send(addUserCommand);

        var addBookingCommand = new AddBookingCommand(
            userResult.Value,
            DateOnly.FromDateTime(DateTime.Today),
            DateOnly.FromDateTime(DateTime.Today.AddDays(2)),
            room.Id);
        var bookingResult = await Sender.Send(addBookingCommand);

        // Act
        var checkInCommand = new CheckInGuestCommand(bookingResult.Value);
        var result = await Sender.Send(checkInCommand);

        // Assert
        result.ShouldBeSuccess();

        var booking = await DbContext.Bookings.FindAsync(bookingResult.Value);
        booking.Should().NotBeNull();
        booking.Status.Should().Be(BookingStatus.CheckedIn);
    }

    [Fact]
    public async Task Should_ReturnFailure_WhenPreviousGuestHasNotCheckedOut()
    {
        // Arrange: the previous guest's stay ended today, but they are still checked in.
        var roomId = await AddRoom(402);
        await SeedStayFromYesterdayAsync(roomId, await AddGuest("previous@test.com"), false);

        var bookingResult = await Sender.Send(
            new AddBookingCommand(await AddGuest("next@test.com"), Today, Today.AddDays(1), roomId));
        bookingResult.ShouldBeSuccess();

        // Act
        var result = await Sender.Send(new CheckInGuestCommand(bookingResult.Value));

        // Assert
        result.ShouldBeFailure(BookingErrors.RoomStillOccupied);
        var booking = await DbContext.Bookings.FindAsync(bookingResult.Value);
        booking!.Status.Should().Be(BookingStatus.Reserved);
    }

    [Fact]
    public async Task Should_CheckIn_WhenPreviousGuestHasCheckedOut()
    {
        // Arrange
        var roomId = await AddRoom(403);
        await SeedStayFromYesterdayAsync(roomId, await AddGuest("previous@test.com"), true);
        (await Sender.Send(new FinishMaintenanceCommand(roomId))).ShouldBeSuccess();

        var bookingResult = await Sender.Send(
            new AddBookingCommand(await AddGuest("next@test.com"), Today, Today.AddDays(1), roomId));
        bookingResult.ShouldBeSuccess();

        // Act
        var result = await Sender.Send(new CheckInGuestCommand(bookingResult.Value));

        // Assert
        result.ShouldBeSuccess();
    }

    [Fact]
    public async Task Should_ReturnFailure_WhenCheckingInBeforeStartDate()
    {
        // Arrange
        var roomId = await AddRoom(404);
        var bookingResult = await Sender.Send(
            new AddBookingCommand(await AddGuest("early@test.com"), Today.AddDays(7), Today.AddDays(9), roomId));
        bookingResult.ShouldBeSuccess();

        // Act
        var result = await Sender.Send(new CheckInGuestCommand(bookingResult.Value));

        // Assert
        result.ShouldBeFailure(BookingErrors.CheckInBeforeStart);
    }

    private async Task<Guid> AddRoom(int roomNumber)
    {
        await Sender.Send(new AddRoomCommand(
            RoomType.Single,
            new RoomLocation(4, roomNumber),
            new List<Feature>(),
            new Money(100, Currency.Usd)));
        var room = await DbContext.Rooms.FirstAsync(r => r.Location.RoomNumber == roomNumber);
        return room.Id;
    }

    private async Task<Guid> AddGuest(string email)
    {
        var userResult = await Sender.Send(
            new AddUserCommand("Guest", "Test", "555555555", "+1", email, new DateOnly(1980, 1, 1)));
        userResult.ShouldBeSuccess();
        return userResult.Value;
    }
}