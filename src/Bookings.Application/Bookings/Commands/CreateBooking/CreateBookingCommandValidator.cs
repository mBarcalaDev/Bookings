using Bookings.Domain.Bookings.ValueObjects;
using Bookings.Domain.Common;
using FluentValidation;

namespace Bookings.Application.Bookings.Commands.CreateBooking;

public sealed class CreateBookingCommandValidator
    : AbstractValidator<CreateBookingCommand>
{
    public CreateBookingCommandValidator(TimeProvider clock)
    {
        RuleFor(x => x.ResourceId)
            .NotEmpty()
            .WithErrorCode("booking.invalid_resource_id")
            .WithMessage("Resource ID is required.");

        RuleFor(x => x.CustomerName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("customer.invalid_name")
            .WithMessage("Customer name is required.")
            .Must(name => name.Trim().Length <= 100)
            .WithErrorCode("customer.invalid_name")
            .WithMessage("Customer name cannot exceed 100 characters.");

        RuleFor(x => x.CustomerEmail)
            .Must(BeValidEmail)
            .WithErrorCode("customer.invalid_email")
            .WithMessage("Customer email is invalid.");

        RuleFor(x => x.Start)
            .Must(start => start > clock.GetUtcNow())
            .WithErrorCode("booking.start_in_past")
            .WithMessage("Start date must be in the future.");

        RuleFor(x => x.End)
            .GreaterThan(x => x.Start)
            .WithErrorCode("booking.invalid_date_range")
            .WithMessage("End date must be after start date.");
    }

    private static bool BeValidEmail(string email)
    {
        try
        {
            _ = new Email(email);
            return true;
        }
        catch (DomainException)
        {
            return false;
        }
    }
}