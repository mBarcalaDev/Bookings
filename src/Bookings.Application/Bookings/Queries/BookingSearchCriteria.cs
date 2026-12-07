namespace Bookings.Application.Bookings.Queries;

public sealed record BookingSearchCriteria(
    string? ResourceId,
    DateTimeOffset? From,
    DateTimeOffset? To,
    int Page,
    int PageSize,
    BookingSort Sort
);