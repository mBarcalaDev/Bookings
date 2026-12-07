using Bookings.Domain.Bookings.Events;
using Bookings.Domain.Bookings.ValueObjects;
using Bookings.Domain.Common;

namespace Bookings.Domain.Bookings;

public sealed class Booking
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public BookingId Id { get; private set; } = null!;
    public ResourceId ResourceId { get; private set; } = null!;
    public Customer Customer { get; private set; } = null!;
    public DateRange Range { get; private set; } = null!;

    public BookingStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ConfirmedAt { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }

    public string? CancellationReason { get; private set; }

    public IReadOnlyCollection<IDomainEvent> DomainEvents =>
        _domainEvents.AsReadOnly();

    private Booking()
    {
    }

    public static Booking Create(
        ResourceId resourceId,
        Customer customer,
        DateRange range,
        TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(resourceId);
        ArgumentNullException.ThrowIfNull(customer);
        ArgumentNullException.ThrowIfNull(range);
        ArgumentNullException.ThrowIfNull(clock);

        var now = clock.GetUtcNow();

        if (range.Start <= now)
        {
            throw new DomainException(
                "booking.start_in_past",
                "The booking must start in the future.");
        }

        var booking = new Booking
        {
            Id = BookingId.New(),
            ResourceId = resourceId,
            Customer = customer,
            Range = range,
            Status = BookingStatus.Pending,
            CreatedAt = now
        };

        booking._domainEvents.Add(new BookingCreated(
            Guid.NewGuid(),
            now,
            booking.Id));

        return booking;
    }

    public void Confirm(bool hasOverlap, TimeProvider clock)
    {
        if (Status != BookingStatus.Pending)
        {
            throw new DomainException(
                "booking.invalid_transition",
                "Only pending bookings can be confirmed.");
        }

        if (hasOverlap)
        {
            throw new DomainException(
                "booking.overlap",
                "The booking overlaps with another confirmed booking.");
        }

        var now = clock.GetUtcNow();

        Status = BookingStatus.Confirmed;
        ConfirmedAt = now;

        _domainEvents.Add(new BookingConfirmed(
            Guid.NewGuid(),
            now,
            Id,
            ResourceId,
            Range,
            Customer.Email));
    }

    public void Cancel(string? reason, TimeProvider clock)
    {
        if (Status != BookingStatus.Pending &&
            Status != BookingStatus.Confirmed)
        {
            throw new DomainException(
                "booking.invalid_transition",
                "The booking cannot be cancelled.");
        }

        var now = clock.GetUtcNow();

        Status = BookingStatus.Cancelled;
        CancelledAt = now;

        CancellationReason = string.IsNullOrWhiteSpace(reason)
            ? null
            : reason.Trim();

        _domainEvents.Add(new BookingCancelled(
            Guid.NewGuid(),
            now,
            Id,
            ResourceId,
            Range,
            Customer.Email,
            CancellationReason));
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}