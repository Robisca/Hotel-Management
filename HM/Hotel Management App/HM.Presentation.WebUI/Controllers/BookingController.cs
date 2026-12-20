using HM.Application.Bookings.CreateBookingForGuest;
using HM.Application.Rooms.FindBestRoom;
using HM.Domain.Abstractions;
using HM.Domain.Shared;
using HM.Presentation.WebUI.ViewModels;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace HM.Presentation.WebUI.Controllers;

public class BookingController : Controller
{
    private readonly IMediator _mediator;
    private readonly ITime _time;

    public BookingController(IMediator mediator, ITime time)
    {
        _mediator = mediator;
        _time = time;
    }

    // GET
    public IActionResult Index()
    {
        // The hotel's today, not the server's: in a container the server usually runs in UTC.
        return View(new SearchRoomViewModel
        {
            StartDate = _time.HotelToday,
            EndDate = _time.HotelToday.AddDays(1),
            Currency = Currency.Ron.Code
        });
    }

    // POST
    [HttpPost]
    public async Task<IActionResult> Search(SearchRoomViewModel model)
    {
        // [Required] makes ModelState invalid when a value is missing; the pattern only extracts the values
        if (!ModelState.IsValid ||
            model is not
            {
                StartDate: { } startDate, EndDate: { } endDate, RoomType: { } roomType, Currency: { } currencyCode
            })
            return View("Index", model);

        var currency = Currency.All.FirstOrDefault(c => c.Code == currencyCode);
        if (currency is null)
        {
            ModelState.AddModelError(nameof(model.Currency), "Unknown currency.");
            return View("Index", model);
        }

        var query = new FindBestRoomQuery(
            startDate,
            endDate,
            roomType,
            currency,
            model.SelectedFeatures);

        var result = await _mediator.Send(query);

        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error.Name);
            return View("Index", model);
        }

        // Map successful search to Confirm view model
        var confirmModel = new ConfirmBookingViewModel
        {
            StartDate = startDate,
            EndDate = endDate,
            RoomType = roomType,
            RoomId = result.Value.RoomId,
            PricePerNightAmount = result.Value.PricePerNight.Amount,
            TotalPriceAmount = result.Value.TotalPrice.Amount,
            Currency = result.Value.Currency,
            Features = result.Value.Features,
            FirstName = model.FirstName,
            LastName = model.LastName,
            Email = model.Email,
            CountryCode = model.CountryCode,
            PhoneNumber = model.PhoneNumber,
            DateOfBirth = model.DateOfBirth
        };

        return View("~/Views/Booking/Confirm.cshtml", confirmModel);
    }

    // POST
    [HttpPost]
    public async Task<IActionResult> Create(ConfirmBookingViewModel model)
    {
        // [Required] makes ModelState invalid when a value is missing; the pattern only extracts the values
        if (!ModelState.IsValid ||
            model is not
            {
                RoomId: { } roomId, StartDate: { } startDate, EndDate: { } endDate, DateOfBirth: { } dateOfBirth
            })
            return View("~/Views/Booking/Confirm.cshtml", model);

        // Create Booking (with implicit User creation if needed)
        var command = new CreateBookingForGuestCommand(
            model.FirstName,
            model.LastName,
            model.Email,
            model.PhoneNumber,
            model.CountryCode,
            dateOfBirth,
            startDate,
            endDate,
            roomId);

        var result = await _mediator.Send(command);

        if (result.IsFailure)
            // Logic error (e.g. room overlap)
            return View("~/Views/Booking/Error.cshtml", result.Error.Name);

        // Success
        return View("~/Views/Booking/Success.cshtml", result.Value);
    }
}