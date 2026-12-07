using Bookings.Application.Bookings.DTOs;
using Bookings.Application.Bookings.Interfaces;
using Bookings.Application.Bookings.Queries;
using Bookings.Application.Common.Models;

namespace Bookings.Application.Tests.TestDoubles;

internal sealed class FakeBookingReadRepository
    : IBookingReadRepository
{
    public BookingDto? BookingToReturn { get; set; }

    public PagedResult<BookingDto> ResultToReturn { get; set; } =
        new(Array.Empty<BookingDto>(), 1, 10, 0);

    public BookingSearchCriteria? LastCriteria { get; private set; }

    public Guid? LastRequestedId { get; private set; }

    public Task<BookingDto?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        LastRequestedId = id;

        return Task.FromResult(BookingToReturn);
    }

    public Task<PagedResult<BookingDto>> GetAsync(
        BookingSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        LastCriteria = criteria;

        return Task.FromResult(ResultToReturn);
    }
}