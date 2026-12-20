using System.Net;
using FluentAssertions;
using HM.Domain.Abstractions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HM.Tests.IntegrationTests.Presentation.WebUI;

/// <summary>
///     Outside Development, an unhandled exception must show the error page, not an empty response.
///     The other web tests run in Development, where the developer exception page is shown instead.
/// </summary>
public class ErrorPageTests
{
    [Fact]
    public async Task Should_ShowErrorPage_When_ARequestFailsInProduction()
    {
        // Arrange: the search page reads the clock, so a clock that throws makes that request fail.
        using var factory = new WebUiTestWebAppFactory().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ITime>();
                services.AddSingleton<ITime, FailingTime>();
            });
        });
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        // Act
        var response = await client.GetAsync("/Booking");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        var html = await response.Content.ReadAsStringAsync();
        html.Should().Contain("Something went wrong");
        html.Should().Contain("Request ID:");
        html.Should().NotContain(FailingTime.Message);
    }

    private sealed class FailingTime : ITime
    {
        public const string Message = "Clock failure for the error page test";

        public DateTime NowUtc => throw new InvalidOperationException(Message);

        public DateOnly HotelToday => throw new InvalidOperationException(Message);
    }
}
