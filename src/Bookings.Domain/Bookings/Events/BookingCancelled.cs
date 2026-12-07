using Bookings.Domain.Common;
using Bookings.Domain.Bookings.ValueObjects;

namespace Bookings.Domain.Bookings.Events;

public sealed record BookingCancelled(
    Guid EventId,
    DateTimeOffset OccurredAtUtc,
    BookingId BookingId,
    ResourceId ResourceId,
    DateRange Range,
    Email CustomerEmail,
    string? Reason
) : IDomainEvent;