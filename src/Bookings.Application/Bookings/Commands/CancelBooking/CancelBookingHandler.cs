using Bookings.Application.Bookings.Interfaces;
using Bookings.Application.Common.Exceptions;
using Bookings.Application.Common.Interfaces;
using Bookings.Domain.Bookings.ValueObjects;
using MediatR;

namespace Bookings.Application.Bookings.Commands.CancelBooking;

public sealed class CancelBookingHandler
    : IRequestHandler<CancelBookingCommand>
{
    private readonly IBookingRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _clock;

    public CancelBookingHandler(
        IBookingRepository repository,
        IUnitOfWork unitOfWork,
        TimeProvider clock)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task Handle(
        CancelBookingCommand request,
        CancellationToken cancellationToken)
    {
        var booking = await _repository.GetByIdAsync(
            new BookingId(request.BookingId),
            cancellationToken);

        if (booking is null)
        {
            throw new BookingNotFoundException(
                request.BookingId);
        }

        booking.Cancel(request.Reason, _clock);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }
}