using Bookings.Application.Bookings.Interfaces;
using Bookings.Application.Common.Interfaces;
using Bookings.Domain.Bookings;
using Bookings.Domain.Bookings.ValueObjects;
using MediatR;

namespace Bookings.Application.Bookings.Commands.CreateBooking;

public sealed class CreateBookingHandler
    : IRequestHandler<CreateBookingCommand, Guid>
{
    private readonly IBookingRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _clock;

    public CreateBookingHandler(
        IBookingRepository repository,
        IUnitOfWork unitOfWork,
        TimeProvider clock)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<Guid> Handle(
        CreateBookingCommand request,
        CancellationToken cancellationToken)
    {
        var resourceId = new ResourceId(request.ResourceId);

        var customer = new Customer(
            request.CustomerName,
            new Email(request.CustomerEmail));

        var range = new DateRange(
            request.Start,
            request.End);

        var booking = Booking.Create(
            resourceId,
            customer,
            range,
            _clock);

        await _repository.AddAsync(
            booking,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return booking.Id.Value;
    }
}