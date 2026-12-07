using FluentValidation;

namespace Bookings.Application.Bookings.Commands.ConfirmBooking;

public sealed class ConfirmBookingCommandValidator
    : AbstractValidator<ConfirmBookingCommand>
{
    public ConfirmBookingCommandValidator()
    {
        RuleFor(x => x.BookingId)
            .NotEmpty()
            .WithErrorCode("booking.invalid_id")
            .WithMessage("Booking ID cannot be empty.");
    }
}