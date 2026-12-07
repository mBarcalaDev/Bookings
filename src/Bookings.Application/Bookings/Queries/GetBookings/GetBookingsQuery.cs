using Bookings.Application.Bookings.DTOs;
using Bookings.Application.Common.Models;
using MediatR;

namespace Bookings.Application.Bookings.Queries.GetBookings;

public sealed record GetBookingsQuery(
    string? ResourceId = null,
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    int Page = 1,
    int PageSize = 10,
    BookingSort Sort = BookingSort.StartAscending
) : IRequest<PagedResult<BookingDto>>;