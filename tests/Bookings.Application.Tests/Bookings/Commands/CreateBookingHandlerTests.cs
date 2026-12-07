using Bookings.Application.Bookings.Commands.CreateBooking;
using Bookings.Application.Tests.TestDoubles;
using Bookings.Domain.Bookings;
using Bookings.Domain.Common;
using Xunit;

namespace Bookings.Application.Tests.Bookings.Commands;

public class CreateBookingHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2030, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly FakeBookingRepository _repository = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly TimeProvider _clock = new FixedTimeProvider(Now);

    [Fact]
    public async Task Handle_WithValidCommand_ShouldCreateBooking()
    {
        var command = new CreateBookingCommand(
            "Room-A",
            "Test Customer",
            "test@example.com",
            Now.AddHours(1),
            Now.AddHours(2));

        var handler = new CreateBookingHandler(
            _repository,
            _unitOfWork,
            _clock);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        var booking = Assert.Single(_repository.Bookings);

        Assert.Equal(booking.Id.Value, result);
        Assert.Equal(BookingStatus.Pending, booking.Status);
        Assert.Equal("Room-A", booking.ResourceId.Value);
        Assert.Equal(1, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Handle_WithPastStart_ShouldNotSaveBooking()
    {
        var command = new CreateBookingCommand(
            "Room-A",
            "Test Customer",
            "test@example.com",
            Now.AddHours(-2),
            Now.AddHours(-1));

        var handler = new CreateBookingHandler(
            _repository,
            _unitOfWork,
            _clock);

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => handler.Handle(command, CancellationToken.None));

        Assert.Equal("booking.start_in_past", exception.Code);
        Assert.Empty(_repository.Bookings);
        Assert.Equal(0, _unitOfWork.SaveChangesCalls);
    }
}