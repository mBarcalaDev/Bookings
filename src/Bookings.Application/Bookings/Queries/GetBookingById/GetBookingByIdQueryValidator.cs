using FluentValidation;

namespace Bookings.Application.Bookings.Queries.GetBookingById;

public sealed class GetBookingByIdQueryValidator
    : AbstractValidator<GetBookingByIdQuery>
{
    public GetBookingByIdQueryValidator()
    {
        RuleFor(x => x.BookingId)
            .NotEmpty()
            .WithErrorCode("booking.invalid_id")
            .WithMessage("Booking ID cannot be empty.");
    }
}