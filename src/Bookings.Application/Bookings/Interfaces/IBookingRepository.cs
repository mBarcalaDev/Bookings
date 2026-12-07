using Bookings.Domain.Bookings;
using Bookings.Domain.Bookings.Specifications;
using Bookings.Domain.Bookings.ValueObjects;

namespace Bookings.Application.Bookings.Interfaces;

public interface IBookingRepository
{
    Task<Booking?> GetByIdAsync(
        BookingId id,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Booking booking,
        CancellationToken cancellationToken = default);

    Task<bool> AnyAsync(
        ConfirmedOverlappingBookingSpec specification,
        CancellationToken cancellationToken = default);
}