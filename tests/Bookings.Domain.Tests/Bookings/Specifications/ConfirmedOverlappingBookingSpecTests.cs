using Bookings.Domain.Bookings;
using Bookings.Domain.Bookings.Specifications;
using Bookings.Domain.Bookings.ValueObjects;
using Xunit;

namespace Bookings.Domain.Tests.Bookings.Specifications;

public class ConfirmedOverlappingBookingSpecTests
{
    private static readonly DateTimeOffset Now =
        new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly TimeProvider Clock =
        new FixedTimeProvider();

    [Theory]
    [InlineData("Room-A", 10.5, 11.5, BookingStatus.Confirmed, true)]
    [InlineData("Room-A", 10, 11, BookingStatus.Confirmed, true)]
    [InlineData("Room-A", 9, 12, BookingStatus.Confirmed, true)]
    [InlineData("Room-A", 9, 10, BookingStatus.Confirmed, false)]
    [InlineData("Room-A", 11, 12, BookingStatus.Confirmed, false)]
    [InlineData("Room-A", 12, 13, BookingStatus.Confirmed, false)]
    [InlineData("Room-B", 10, 11, BookingStatus.Confirmed, false)]
    [InlineData("Room-A", 10, 11, BookingStatus.Pending, false)]
    [InlineData("Room-A", 10, 11, BookingStatus.Cancelled, false)]
    public void Specification_ShouldMatchExpectedBookings(
        string resourceId,
        double start,
        double end,
        BookingStatus status,
        bool expected)
    {
        var booking = CreateBooking(resourceId, start, end, status);

        var specification = new ConfirmedOverlappingBookingSpec(
            new ResourceId("Room-A"),
            new DateRange(Now.AddHours(10), Now.AddHours(11)),
            BookingId.New());

        var predicate = specification.ToExpression().Compile();

        var result = predicate(booking);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void Specification_ShouldExcludeOwnBooking()
    {
        var booking = CreateBooking(
            "Room-A", 10, 11, BookingStatus.Confirmed);

        var specification = new ConfirmedOverlappingBookingSpec(
            booking.ResourceId,
            booking.Range,
            booking.Id);

        var predicate = specification.ToExpression().Compile();

        Assert.False(predicate(booking));
    }

    private static Booking CreateBooking(
        string resourceId,
        double start,
        double end,
        BookingStatus status)
    {
        var booking = Booking.Create(
            new ResourceId(resourceId),
            new Customer(
                "Test Customer",
                new Email("test@example.com")),
            new DateRange(
                Now.AddHours(start),
                Now.AddHours(end)),
            Clock);

        if (status == BookingStatus.Confirmed)
        {
            booking.Confirm(false, Clock);
        }

        if (status == BookingStatus.Cancelled)
        {
            booking.Cancel(null, Clock);
        }

        return booking;
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}