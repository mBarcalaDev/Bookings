using FluentValidation;

namespace Bookings.Application.Bookings.Commands.CancelBooking;

public sealed class CancelBookingCommandValidator
    : AbstractValidator<CancelBookingCommand>
{
    public CancelBookingCommandValidator()
    {
        RuleFor(x => x.BookingId)
            .NotEmpty()
            .WithErrorCode("booking.invalid_id")
            .WithMessage("Booking ID cannot be empty.");
    }
}