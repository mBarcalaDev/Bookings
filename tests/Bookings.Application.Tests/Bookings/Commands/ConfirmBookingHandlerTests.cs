using Bookings.Application.Bookings.Commands.ConfirmBooking;
using Bookings.Application.Common.Exceptions;
using Bookings.Application.Tests.TestDoubles;
using Bookings.Domain.Bookings;
using Bookings.Domain.Bookings.Events;
using Bookings.Domain.Bookings.ValueObjects;
using Bookings.Domain.Common;
using Xunit;

namespace Bookings.Application.Tests.Bookings.Commands;

public class ConfirmBookingHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly FakeBookingRepository _repository = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly TimeProvider _clock = new FixedTimeProvider(Now);

    [Fact]
    public async Task Handle_WithoutOverlap_ShouldConfirmBooking()
    {
        var booking = CreateBooking(10, 11);
        _repository.Bookings.Add(booking);

        var handler = new ConfirmBookingHandler(
            _repository,
            _unitOfWork,
            _clock);

        var command = new ConfirmBookingCommand(booking.Id.Value);

        await handler.Handle(command, CancellationToken.None);

        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.Single(
            booking.DomainEvents.OfType<BookingConfirmed>());

        Assert.Equal(1, _repository.AnyCalls);
        Assert.Equal(1, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Handle_WithOverlap_ShouldNotConfirmBooking()
    {
        var existingBooking = CreateBooking(10, 11);
        existingBooking.Confirm(false, _clock);

        var booking = CreateBooking(10.5, 11.5);

        _repository.Bookings.Add(existingBooking);
        _repository.Bookings.Add(booking);

        var handler = new ConfirmBookingHandler(
            _repository,
            _unitOfWork,
            _clock);

        var command = new ConfirmBookingCommand(booking.Id.Value);

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => handler.Handle(command, CancellationToken.None));

        Assert.Equal("booking.overlap", exception.Code);
        Assert.Equal(BookingStatus.Pending, booking.Status);

        Assert.Empty(
            booking.DomainEvents.OfType<BookingConfirmed>());

        Assert.Equal(1, _repository.AnyCalls);
        Assert.Equal(0, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Handle_WithAdjacentBooking_ShouldConfirmBooking()
    {
        var existingBooking = CreateBooking(10, 11);
        existingBooking.Confirm(false, _clock);

        var booking = CreateBooking(11, 12);

        _repository.Bookings.Add(existingBooking);
        _repository.Bookings.Add(booking);

        var handler = new ConfirmBookingHandler(
            _repository,
            _unitOfWork,
            _clock);

        var command = new ConfirmBookingCommand(booking.Id.Value);

        await handler.Handle(command, CancellationToken.None);

        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.Equal(1, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Handle_WhenBookingDoesNotExist_ShouldThrow()
    {
        var handler = new ConfirmBookingHandler(
            _repository,
            _unitOfWork,
            _clock);

        var command = new ConfirmBookingCommand(Guid.NewGuid());

        var exception =
            await Assert.ThrowsAsync<BookingNotFoundException>(
                () => handler.Handle(command, CancellationToken.None));

        Assert.Equal("booking.not_found", exception.Code);
        Assert.Equal(0, _repository.AnyCalls);
        Assert.Equal(0, _unitOfWork.SaveChangesCalls);
    }

    private Booking CreateBooking(double start, double end)
    {
        return Booking.Create(
            new ResourceId("Room-A"),
            new Customer(
                "Test Customer",
                new Email("test@example.com")),
            new DateRange(
                Now.AddHours(start),
                Now.AddHours(end)),
            _clock);
    }
}