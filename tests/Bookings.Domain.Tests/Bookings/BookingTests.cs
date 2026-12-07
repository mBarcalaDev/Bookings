using Bookings.Domain.Bookings;
using Bookings.Domain.Bookings.Events;
using Bookings.Domain.Bookings.ValueObjects;
using Bookings.Domain.Common;
using Xunit;

namespace Bookings.Domain.Tests.Bookings;

public class BookingTests
{
    private static readonly DateTimeOffset Now =
        new(2030, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private static readonly TimeProvider Clock =
        new FixedTimeProvider(Now);

    [Fact]
    public void Create_ShouldCreatePendingBooking()
    {
        var booking = CreateBooking();

        Assert.Equal(BookingStatus.Pending, booking.Status);
        Assert.NotEqual(Guid.Empty, booking.Id.Value);
        Assert.Equal(Now, booking.CreatedAt);
        Assert.Null(booking.ConfirmedAt);
        Assert.Null(booking.CancelledAt);

        var domainEvent = Assert.IsType<BookingCreated>(
            Assert.Single(booking.DomainEvents));

        Assert.Equal(booking.Id, domainEvent.BookingId);
        Assert.Equal(Now, domainEvent.OccurredAtUtc);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void Create_WithStartNotInFuture_ShouldThrow(int hours)
    {
        var exception = Assert.Throws<DomainException>(() =>
            CreateBooking(Now.AddHours(hours)));

        Assert.Equal("booking.start_in_past", exception.Code);
    }

    [Fact]
    public void Confirm_WithoutOverlap_ShouldConfirmBooking()
    {
        var booking = CreateBooking();

        booking.Confirm(false, Clock);

        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.Equal(Now, booking.ConfirmedAt);

        var domainEvent = Assert.Single(
            booking.DomainEvents.OfType<BookingConfirmed>());

        Assert.Equal(booking.Id, domainEvent.BookingId);
        Assert.Equal(booking.ResourceId, domainEvent.ResourceId);
        Assert.Equal(booking.Range, domainEvent.Range);
        Assert.Equal(booking.Customer.Email, domainEvent.CustomerEmail);
    }

    [Fact]
    public void Confirm_WithOverlap_ShouldThrow()
    {
        var booking = CreateBooking();

        var exception = Assert.Throws<DomainException>(() =>
            booking.Confirm(true, Clock));

        Assert.Equal("booking.overlap", exception.Code);
        Assert.Equal(BookingStatus.Pending, booking.Status);
        Assert.Null(booking.ConfirmedAt);

        Assert.Single(booking.DomainEvents);
        Assert.Empty(
            booking.DomainEvents.OfType<BookingConfirmed>());
    }

    [Fact]
    public void Confirm_WhenAlreadyConfirmed_ShouldThrow()
    {
        var booking = CreateBooking();
        booking.Confirm(false, Clock);

        var exception = Assert.Throws<DomainException>(() =>
            booking.Confirm(false, Clock));

        Assert.Equal("booking.invalid_transition", exception.Code);
        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.Equal(2, booking.DomainEvents.Count);
    }

    [Fact]
    public void Confirm_WhenCancelled_ShouldThrow()
    {
        var booking = CreateBooking();
        booking.Cancel(null, Clock);

        var exception = Assert.Throws<DomainException>(() =>
            booking.Confirm(false, Clock));

        Assert.Equal("booking.invalid_transition", exception.Code);
        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.Equal(2, booking.DomainEvents.Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Cancel_FromValidStatus_ShouldCancelBooking(
        bool previouslyConfirmed)
    {
        var booking = CreateBooking();

        if (previouslyConfirmed)
        {
            booking.Confirm(false, Clock);
        }

        booking.Cancel("Change of plans", Clock);

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.Equal(Now, booking.CancelledAt);
        Assert.Equal("Change of plans", booking.CancellationReason);

        var domainEvent = Assert.Single(
            booking.DomainEvents.OfType<BookingCancelled>());

        Assert.Equal(booking.Id, domainEvent.BookingId);
        Assert.Equal("Change of plans", domainEvent.Reason);
    }

    [Fact]
    public void Cancel_WithoutReason_ShouldCancelBooking()
    {
        var booking = CreateBooking();

        booking.Cancel(null, Clock);

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.Null(booking.CancellationReason);
    }

    [Fact]
    public void Cancel_WhenAlreadyCancelled_ShouldThrow()
    {
        var booking = CreateBooking();
        booking.Cancel(null, Clock);

        var exception = Assert.Throws<DomainException>(() =>
            booking.Cancel("Another reason", Clock));

        Assert.Equal("booking.invalid_transition", exception.Code);
        Assert.Null(booking.CancellationReason);
        Assert.Equal(2, booking.DomainEvents.Count);
    }

    [Fact]
    public void ClearDomainEvents_ShouldRemoveRegisteredEvents()
    {
        var booking = CreateBooking();

        booking.ClearDomainEvents();

        Assert.Empty(booking.DomainEvents);
    }

    private static Booking CreateBooking(
        DateTimeOffset? start = null)
    {
        var bookingStart = start ?? Now.AddHours(1);

        return Booking.Create(
            new ResourceId("Room-A"),
            new Customer(
                "Test Customer",
                new Email("test@example.com")),
            new DateRange(
                bookingStart,
                bookingStart.AddHours(1)),
            Clock);
    }

    private sealed class FixedTimeProvider(
        DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}