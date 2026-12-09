namespace Bookings.Api.Contracts;

public sealed record CustomerRequest(
    string? Name,
    string? Email
);