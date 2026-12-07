using Bookings.Application.Bookings.Interfaces;
using Bookings.Application.Common.Exceptions;
using Bookings.Application.Common.Interfaces;
using Bookings.Domain.Bookings.Specifications;
using Bookings.Domain.Bookings.ValueObjects;
using MediatR;

namespace Bookings.Application.Bookings.Commands.ConfirmBooking;

public sealed class ConfirmBookingHandler
    : IRequestHandler<ConfirmBookingCommand>
{
    private readonly IBookingRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _clock;

    public ConfirmBookingHandler(
        IBookingRepository repository,
        IUnitOfWork unitOfWork,
        TimeProvider clock)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task Handle(
        ConfirmBookingCommand request,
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

        var specification =
            new ConfirmedOverlappingBookingSpec(
                booking.ResourceId,
                booking.Range,
                booking.Id);

        var hasOverlap = await _repository.AnyAsync(
            specification,
            cancellationToken);

        booking.Confirm(hasOverlap, _clock);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }
}