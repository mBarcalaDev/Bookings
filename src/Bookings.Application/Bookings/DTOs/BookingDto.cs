namespace Bookings.Application.Bookings.DTOs;

public sealed record BookingDto(
    Guid Id,
    string ResourceId,
    CustomerDto Customer,
    DateTimeOffset Start,
    DateTimeOffset End,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ConfirmedAt,
    DateTimeOffset? CancelledAt,
    string? CancellationReason
);