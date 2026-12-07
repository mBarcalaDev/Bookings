using MediatR;

namespace Bookings.Application.Bookings.Commands.ConfirmBooking;

public sealed record ConfirmBookingCommand(
    Guid BookingId
) : IRequest;