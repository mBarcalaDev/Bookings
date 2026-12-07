using Bookings.Application.Bookings.Commands.CancelBooking;
using Bookings.Application.Bookings.Commands.ConfirmBooking;
using Bookings.Application.Bookings.Queries;
using Bookings.Application.Bookings.Queries.GetBookings;
using Bookings.Application.Bookings.Queries.GetBookingById;
using Xunit;

namespace Bookings.Application.Tests.Bookings.Validators;

public class RequestValidatorsTests
{
    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    [InlineData(int.MaxValue, 100)]
    public void GetBookings_WithInvalidPagination_ShouldFail(
        int page,
        int pageSize)
    {
        var validator = new GetBookingsQueryValidator();

        var result = validator.Validate(
            new GetBookingsQuery(
                Page: page,
                PageSize: pageSize));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void GetBookings_WithInvalidDateRange_ShouldFail()
    {
        var validator = new GetBookingsQueryValidator();

        var from = new DateTimeOffset(
            2030, 1, 1, 10, 0, 0, TimeSpan.Zero);

        var result = validator.Validate(
            new GetBookingsQuery(
                From: from,
                To: from.AddHours(-1)));

        Assert.False(result.IsValid);

        Assert.Contains(result.Errors,
            error => error.ErrorCode == "booking.invalid_date_range");
    }

    [Fact]
    public void GetBookings_WithInvalidSort_ShouldFail()
    {
        var validator = new GetBookingsQueryValidator();

        var result = validator.Validate(
            new GetBookingsQuery(Sort: (BookingSort)999));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void GetBookings_WithDefaultValues_ShouldBeValid()
    {
        var validator = new GetBookingsQueryValidator();

        var result = validator.Validate(new GetBookingsQuery());

        Assert.True(result.IsValid);
    }

    [Fact]
    public void ConfirmBooking_WithEmptyId_ShouldFail()
    {
        var validator = new ConfirmBookingCommandValidator();

        var result = validator.Validate(
            new ConfirmBookingCommand(Guid.Empty));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void CancelBooking_WithEmptyId_ShouldFail()
    {
        var validator = new CancelBookingCommandValidator();

        var result = validator.Validate(
            new CancelBookingCommand(Guid.Empty, null));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void GetBookingById_WithEmptyId_ShouldFail()
    {
        var validator = new GetBookingByIdQueryValidator();

        var result = validator.Validate(
            new GetBookingByIdQuery(Guid.Empty));

        Assert.False(result.IsValid);
    }
}