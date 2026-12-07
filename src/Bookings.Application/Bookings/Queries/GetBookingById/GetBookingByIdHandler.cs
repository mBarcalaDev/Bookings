using Bookings.Application.Bookings.DTOs;
using Bookings.Application.Bookings.Interfaces;
using Bookings.Application.Common.Exceptions;
using MediatR;

namespace Bookings.Application.Bookings.Queries.GetBookingById;

public sealed class GetBookingByIdHandler
    : IRequestHandler<GetBookingByIdQuery, BookingDto>
{
    private readonly IBookingReadRepository _repository;

    public GetBookingByIdHandler(
        IBookingReadRepository repository)
    {
        _repository = repository;
    }

    public async Task<BookingDto> Handle(
        GetBookingByIdQuery request,
        CancellationToken cancellationToken)
    {
        var booking = await _repository.GetByIdAsync(
            request.BookingId,
            cancellationToken);

        if (booking is null)
        {
            throw new BookingNotFoundException(
                request.BookingId);
        }

        return booking;
    }
}