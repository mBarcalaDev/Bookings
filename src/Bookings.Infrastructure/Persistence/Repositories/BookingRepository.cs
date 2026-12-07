using Bookings.Application.Bookings.Interfaces;
using Bookings.Domain.Bookings;
using Bookings.Domain.Bookings.Specifications;
using Bookings.Domain.Bookings.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Bookings.Infrastructure.Persistence.Repositories;

public sealed class BookingRepository : IBookingRepository
{
    private readonly BookingsDbContext _context;

    public BookingRepository(BookingsDbContext context)
    {
        _context = context;
    }

    public Task<Booking?> GetByIdAsync(
        BookingId id,
        CancellationToken cancellationToken = default)
    {
        return _context.Bookings
            .SingleOrDefaultAsync(
                booking => booking.Id == id,
                cancellationToken);
    }

    public async Task AddAsync(
        Booking booking,
        CancellationToken cancellationToken = default)
    {
        await _context.Bookings.AddAsync(
            booking,
            cancellationToken);
    }

    public Task<bool> AnyAsync(
        ConfirmedOverlappingBookingSpec specification,
        CancellationToken cancellationToken = default)
    {
        return _context.Bookings.AnyAsync(
            specification.ToExpression(),
            cancellationToken);
    }
}