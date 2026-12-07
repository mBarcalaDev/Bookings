using Bookings.Application.Bookings.Commands.CancelBooking;
using Bookings.Application.Common.Exceptions;
using Bookings.Application.Tests.TestDoubles;
using Bookings.Domain.Bookings;
using Bookings.Domain.Bookings.Events;
using Bookings.Domain.Bookings.ValueObjects;
using Bookings.Domain.Common;
using Xunit;

namespace Bookings.Application.Tests.Bookings.Commands;

public class CancelBookingHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2030, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly FakeBookingRepository _repository = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly TimeProvider _clock = new FixedTimeProvider(Now);

    [Fact]
    public async Task Handle_WithValidBooking_ShouldCancelBooking()
    {
        var booking = CreateBooking();
        _repository.Bookings.Add(booking);

        var handler = new CancelBookingHandler(
            _repository,
            _unitOfWork,
            _clock);

        var command = new CancelBookingCommand(
            booking.Id.Value,
            "Change of plans");

        await handler.Handle(command, CancellationToken.None);

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.Equal("Change of plans", booking.CancellationReason);

        Assert.Single(
            booking.DomainEvents.OfType<BookingCancelled>());

        Assert.Equal(1, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Handle_WhenAlreadyCancelled_ShouldNotSave()
    {
        var booking = CreateBooking();
        booking.Cancel(null, _clock);

        _repository.Bookings.Add(booking);

        var handler = new CancelBookingHandler(
            _repository,
            _unitOfWork,
            _clock);

        var command = new CancelBookingCommand(
            booking.Id.Value,
            "Another reason");

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => handler.Handle(command, CancellationToken.None));

        Assert.Equal("booking.invalid_transition", exception.Code);
        Assert.Null(booking.CancellationReason);
        Assert.Equal(0, _unitOfWork.SaveChangesCalls);

        Assert.Single(
            booking.DomainEvents.OfType<BookingCancelled>());
    }

    [Fact]
    public async Task Handle_WhenBookingDoesNotExist_ShouldThrow()
    {
        var handler = new CancelBookingHandler(
            _repository,
            _unitOfWork,
            _clock);

        var command = new CancelBookingCommand(
            Guid.NewGuid(),
            null);

        await Assert.ThrowsAsync<BookingNotFoundException>(
            () => handler.Handle(command, CancellationToken.None));

        Assert.Equal(0, _unitOfWork.SaveChangesCalls);
    }

    private Booking CreateBooking()
    {
        return Booking.Create(
            new ResourceId("Room-A"),
            new Customer(
                "Test Customer",
                new Email("test@example.com")),
            new DateRange(
                Now.AddHours(1),
                Now.AddHours(2)),
            _clock);
    }
}