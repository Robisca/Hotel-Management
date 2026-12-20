using HM.Application.Abstractions.Data;
using HM.Domain.Abstractions;
using HM.Domain.Bookings.Abstractions;
using HM.Domain.Bookings.Services;
using HM.Domain.Reviews.Abstractions;
using HM.Domain.Rooms.Abstractions;
using HM.Domain.Users.Abstractions;
using HM.Infrastructure.DateTimeProvider;
using HM.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HM.Infrastructure;

/// <summary>
///     Adds necessary services to the IServiceCollection for the infrastructure layer to work correctly.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureDependencyInjection(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Resolved here so that an unknown time zone id fails at startup, not at the first booking.
        services.AddSingleton<ITime>(new Time(GetHotelTimeZone(configuration), TimeProvider.System));

        services.AddDbContext<ApplicationDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("Database");
            options.UseSqlServer(connectionString);
        });

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoomRepository, RoomRepository>();
        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<IPricingService, PricingService>();
        services.AddScoped<IReviewRepository, ReviewRepository>();

        return services;
    }

    /// <summary>
    ///     The hotel's time zone, from the "Hotel:TimeZone" setting (an IANA or Windows id, e.g. "Europe/Bucharest"),
    ///     or the machine's local time zone if it is not set. Set it wherever the machine's zone is not the hotel's,
    ///     e.g. in a container, which usually runs in UTC.
    /// </summary>
    private static TimeZoneInfo GetHotelTimeZone(IConfiguration configuration)
    {
        var timeZoneId = configuration["Hotel:TimeZone"];

        return string.IsNullOrWhiteSpace(timeZoneId)
            ? TimeZoneInfo.Local
            : TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
    }
}