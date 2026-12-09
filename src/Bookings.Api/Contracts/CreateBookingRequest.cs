namespace Bookings.Api.Contracts;

public sealed record CreateBookingRequest(
    string? ResourceId,
    CustomerRequest? Customer,
    DateTimeOffset? Start,
    DateTimeOffset? End
);