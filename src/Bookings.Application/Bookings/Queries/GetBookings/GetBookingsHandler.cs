using Bookings.Application.Bookings.DTOs;
using Bookings.Application.Bookings.Interfaces;
using Bookings.Application.Common.Models;
using MediatR;

namespace Bookings.Application.Bookings.Queries.GetBookings;

public sealed class GetBookingsHandler
    : IRequestHandler<GetBookingsQuery, PagedResult<BookingDto>>
{
    private readonly IBookingReadRepository _repository;

    public GetBookingsHandler(
        IBookingReadRepository repository)
    {
        _repository = repository;
    }

    public Task<PagedResult<BookingDto>> Handle(
        GetBookingsQuery request,
        CancellationToken cancellationToken)
    {
        var criteria = new BookingSearchCriteria(
            string.IsNullOrWhiteSpace(request.ResourceId)
                ? null
                : request.ResourceId.Trim(),
            request.From?.ToUniversalTime(),
            request.To?.ToUniversalTime(),
            request.Page,
            request.PageSize,
            request.Sort);

        return _repository.GetAsync(
            criteria,
            cancellationToken);
    }
}