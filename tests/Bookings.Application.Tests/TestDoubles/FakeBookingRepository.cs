using Bookings.Application.Bookings.Interfaces;
using Bookings.Domain.Bookings;
using Bookings.Domain.Bookings.Specifications;
using Bookings.Domain.Bookings.ValueObjects;

namespace Bookings.Application.Tests.TestDoubles;

internal sealed class FakeBookingRepository : IBookingRepository
{
    public List<Booking> Bookings { get; } = new();

    public int AnyCalls { get; private set; }

    public Task<Booking?> GetByIdAsync(
        BookingId id,
        CancellationToken cancellationToken = default)
    {
        var booking = Bookings.SingleOrDefault(b => b.Id == id);

        return Task.FromResult(booking);
    }

    public Task AddAsync(
        Booking booking,
        CancellationToken cancellationToken = default)
    {
        Bookings.Add(booking);

        return Task.CompletedTask;
    }

    public Task<bool> AnyAsync(
        ConfirmedOverlappingBookingSpec specification,
        CancellationToken cancellationToken = default)
    {
        AnyCalls++;

        var predicate = specification.ToExpression().Compile();

        return Task.FromResult(Bookings.Any(predicate));
    }
}