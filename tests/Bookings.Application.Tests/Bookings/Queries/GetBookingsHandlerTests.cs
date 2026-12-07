using Bookings.Application.Bookings.DTOs;
using Bookings.Application.Bookings.Queries;
using Bookings.Application.Bookings.Queries.GetBookings;
using Bookings.Application.Common.Models;
using Bookings.Application.Tests.TestDoubles;
using Xunit;

namespace Bookings.Application.Tests.Bookings.Queries;

public class GetBookingsHandlerTests
{
    private readonly FakeBookingReadRepository _repository = new();

    [Fact]
    public async Task Handle_WithDefaultQuery_ShouldUseDefaultCriteria()
    {
        var handler = new GetBookingsHandler(_repository);

        await handler.Handle(
            new GetBookingsQuery(),
            CancellationToken.None);

        var criteria = Assert.IsType<BookingSearchCriteria>(
            _repository.LastCriteria);

        Assert.Null(criteria.ResourceId);
        Assert.Null(criteria.From);
        Assert.Null(criteria.To);
        Assert.Equal(1, criteria.Page);
        Assert.Equal(10, criteria.PageSize);
        Assert.Equal(BookingSort.StartAscending, criteria.Sort);
    }

    [Fact]
    public async Task Handle_WithFilters_ShouldPassCriteriaToRepository()
    {
        var from = new DateTimeOffset(
            2030, 1, 1, 10, 0, 0, TimeSpan.FromHours(2));

        var to = from.AddHours(2);

        var query = new GetBookingsQuery(
            "  Room-A  ",
            from,
            to,
            2,
            20,
            BookingSort.StartDescending);

        var handler = new GetBookingsHandler(_repository);

        await handler.Handle(query, CancellationToken.None);

        var criteria = Assert.IsType<BookingSearchCriteria>(
            _repository.LastCriteria);

        Assert.Equal("Room-A", criteria.ResourceId);
        Assert.Equal(from.ToUniversalTime(), criteria.From);
        Assert.Equal(to.ToUniversalTime(), criteria.To);
        Assert.Equal(TimeSpan.Zero, criteria.From!.Value.Offset);
        Assert.Equal(TimeSpan.Zero, criteria.To!.Value.Offset);
        Assert.Equal(2, criteria.Page);
        Assert.Equal(20, criteria.PageSize);
        Assert.Equal(BookingSort.StartDescending, criteria.Sort);
    }

    [Fact]
    public async Task Handle_ShouldReturnRepositoryResult()
    {
        var expected = new PagedResult<BookingDto>(
            Array.Empty<BookingDto>(),
            2,
            10,
            7);

        _repository.ResultToReturn = expected;

        var handler = new GetBookingsHandler(_repository);

        var result = await handler.Handle(
            new GetBookingsQuery(Page: 2),
            CancellationToken.None);

        Assert.Same(expected, result);
    }
}