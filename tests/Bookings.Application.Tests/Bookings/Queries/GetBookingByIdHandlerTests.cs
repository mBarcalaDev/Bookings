using Bookings.Application.Bookings.DTOs;
using Bookings.Application.Bookings.Queries.GetBookingById;
using Bookings.Application.Common.Exceptions;
using Bookings.Application.Tests.TestDoubles;
using Xunit;

namespace Bookings.Application.Tests.Bookings.Queries;

public class GetBookingByIdHandlerTests
{
    private readonly FakeBookingReadRepository _repository = new();

    [Fact]
    public async Task Handle_WhenBookingExists_ShouldReturnBooking()
    {
        var now = new DateTimeOffset(
            2030, 1, 1, 9, 0, 0, TimeSpan.Zero);

        var booking = new BookingDto(
            Guid.NewGuid(),
            "Room-A",
            new CustomerDto(
                "Test Customer",
                "test@example.com"),
            now.AddHours(1),
            now.AddHours(2),
            "Pending",
            now,
            null,
            null,
            null);

        _repository.BookingToReturn = booking;

        var handler = new GetBookingByIdHandler(_repository);

        var result = await handler.Handle(
            new GetBookingByIdQuery(booking.Id),
            CancellationToken.None);

        Assert.Equal(booking.Id, _repository.LastRequestedId);
        Assert.Equal(booking, result);
    }

    [Fact]
    public async Task Handle_WhenBookingDoesNotExist_ShouldThrow()
    {
        var id = Guid.NewGuid();

        var handler = new GetBookingByIdHandler(_repository);

        var exception =
            await Assert.ThrowsAsync<BookingNotFoundException>(
                () => handler.Handle(
                    new GetBookingByIdQuery(id),
                    CancellationToken.None));

        Assert.Equal("booking.not_found", exception.Code);
        Assert.Equal(id, _repository.LastRequestedId);
    }
}