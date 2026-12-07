using Bookings.Application.Bookings.DTOs;
using MediatR;

namespace Bookings.Application.Bookings.Queries.GetBookingById;

public sealed record GetBookingByIdQuery(
    Guid BookingId
) : IRequest<BookingDto>;