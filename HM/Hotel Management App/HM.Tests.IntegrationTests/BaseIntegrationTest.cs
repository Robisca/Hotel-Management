using HM.Domain.Abstractions;
using HM.Domain.Bookings.Entities;
using HM.Domain.Bookings.Value_Objects;
using HM.Domain.Shared;
using HM.Infrastructure.Repositories;
using HM.Tests.IntegrationTests.Extensions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace HM.Tests.IntegrationTests;

public abstract class BaseIntegrationTest : IClassFixture<IntegrationTestWebAppFactory>
{
    protected readonly ApplicationDbContext DbContext;
    protected readonly ISender Sender;
    protected readonly IServiceProvider ServiceProvider;

    protected BaseIntegrationTest(IntegrationTestWebAppFactory factory)
    {
        var scope = factory.Services.CreateScope();
        ServiceProvider = scope.ServiceProvider;

        Sender = scope.ServiceProvider.GetRequiredService<ISender>();

        DbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    }

    /// <summary>The application's clock.</summary>
    protected ITime Time => ServiceProvider.GetRequiredService<ITime>();

    /// <summary>Today in the hotel's time zone, as the application's clock gives it.</summary>
    protected DateOnly Today => Time.HotelToday;

    /// <summary>
    ///     Saves a stay from yesterday to today whose guest has checked in, and also checked out if
    ///     <paramref name="checkedOut" /> is true. The commands cannot create it: a booking cannot start in the past.
    ///     Saving it publishes its domain events, so the room goes through the same states as with the commands.
    /// </summary>
    protected async Task<Booking> SeedStayFromYesterdayAsync(Guid roomId, Guid userId, bool checkedOut)
    {
        var now = Time.NowUtc;
        var today = Time.HotelToday;

        var booking = Booking.Reserve(roomId, userId, DateRange.Create(today.AddDays(-1), today).Value,
            now.AddDays(-2), today.AddDays(-2), new Money(100, Currency.Usd)).Value;
        booking.CheckIn(now.AddDays(-1), today.AddDays(-1)).ShouldBeSuccess();
        if (checkedOut)
            booking.CheckOut(now).ShouldBeSuccess();

        DbContext.Bookings.Add(booking);
        await DbContext.SaveChangesAsync();

        return booking;
    }
}
