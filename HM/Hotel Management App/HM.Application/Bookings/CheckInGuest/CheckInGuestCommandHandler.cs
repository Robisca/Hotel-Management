using HM.Application.Abstractions.Messaging;
using HM.Domain.Abstractions;
using HM.Domain.Bookings;
using HM.Domain.Bookings.Abstractions;

namespace HM.Application.Bookings.CheckInGuest;

internal sealed class CheckInGuestCommandHandler : ICommandHandler<CheckInGuestCommand, Result>
{
    private readonly IBookingRepository _bookingRepository;
    private readonly ITime _time;
    private readonly IUnitOfWork _unitOfWork;

    public CheckInGuestCommandHandler(IUnitOfWork unitOfWork, IBookingRepository bookingRepository, ITime time)
    {
        _unitOfWork = unitOfWork;
        _bookingRepository = bookingRepository;
        _time = time;
    }

    public async Task<Result> Handle(CheckInGuestCommand request, CancellationToken cancellationToken)
    {
        var bookingResult = await _bookingRepository.GetByIdAsync(request.BookingId, cancellationToken);
        if (bookingResult.IsFailure)
            return Result.Failure(bookingResult.Error);

        var booking = bookingResult.Value;

        // Checked before CheckIn changes the booking, so a refused check-in leaves nothing to undo.
        if (await _bookingRepository.IsRoomOccupiedByAnotherGuestAsync(booking, cancellationToken))
            return Result.Failure(BookingErrors.RoomStillOccupied);

        var result = booking.CheckIn(_time.NowUtc, _time.HotelToday);

        if (result.IsFailure)
            return Result.Failure(result.Error);

        await _bookingRepository.Update(booking.Id, booking, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}