using FluentValidation;

namespace Bookings.Application.Bookings.Queries.GetBookings;

public sealed class GetBookingsQueryValidator
    : AbstractValidator<GetBookingsQuery>
{
    public GetBookingsQueryValidator()
    {
        RuleFor(x => x.Page)
            .Cascade(CascadeMode.Stop)
            .GreaterThan(0)
            .WithErrorCode("pagination.invalid_page")
            .WithMessage("Page must be greater than zero.")
            .Must((query, page) =>
                query.PageSize <= 0 ||
                ((long)page - 1) * query.PageSize <= int.MaxValue)
            .WithErrorCode("pagination.invalid_page")
            .WithMessage("Page exceeds the supported range.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithErrorCode("pagination.invalid_page_size")
            .WithMessage("Page size must be between 1 and 100.");

        RuleFor(x => x.To)
            .Must((query, to) =>
                !query.From.HasValue ||
                !to.HasValue ||
                query.From.Value < to.Value)
            .WithErrorCode("booking.invalid_date_range")
            .WithMessage("From date must be before to date.");

        RuleFor(x => x.Sort)
            .IsInEnum()
            .WithErrorCode("booking.invalid_sort")
            .WithMessage("Invalid sort criteria.");
    }
}