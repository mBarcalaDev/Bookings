using Bookings.Domain.Common;
using Bookings.Domain.Bookings.ValueObjects;

namespace Bookings.Domain.Bookings.Events;

public sealed record BookingCreated(
    Guid EventId,
    DateTimeOffset OccurredAtUtc,
    BookingId BookingId
) : IDomainEvent;