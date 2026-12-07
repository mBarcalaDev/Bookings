using Bookings.Application.Bookings.DTOs;
using Bookings.Application.Bookings.Interfaces;
using Bookings.Application.Bookings.Queries;
using Bookings.Application.Common.Models;
using Bookings.Domain.Bookings;
using Bookings.Domain.Bookings.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Bookings.Infrastructure.Persistence.Repositories;

public sealed class BookingReadRepository
    : IBookingReadRepository
{
    private readonly BookingsDbContext _context;

    public BookingReadRepository(BookingsDbContext context)
    {
        _context = context;
    }

    public async Task<BookingDto?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var bookingId = new BookingId(id);

        var booking = await _context.Bookings
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == bookingId,
                cancellationToken);

        return booking is null
            ? null
            : MapToDto(booking);
    }

    public async Task<PagedResult<BookingDto>> GetAsync(
        BookingSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Booking> query = _context.Bookings
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(criteria.ResourceId))
        {
            var resourceId = new ResourceId(criteria.ResourceId);

            query = query.Where(
                x => x.ResourceId == resourceId);
        }

        if (criteria.From.HasValue)
        {
            var from = criteria.From.Value.ToUniversalTime();

            query = query.Where(
                x => x.Range.End > from);
        }

        if (criteria.To.HasValue)
        {
            var to = criteria.To.Value.ToUniversalTime();

            query = query.Where(
                x => x.Range.Start < to);
        }

        var totalCount = await query.CountAsync(
            cancellationToken);

        var orderedQuery = criteria.Sort switch
        {
            BookingSort.StartDescending =>
                query.OrderByDescending(x => x.Range.Start),

            BookingSort.CreatedAtAscending =>
                query.OrderBy(x => x.CreatedAt),

            BookingSort.CreatedAtDescending =>
                query.OrderByDescending(x => x.CreatedAt),

            _ => query.OrderBy(x => x.Range.Start)
        };

        var bookings = await orderedQuery
            .ThenBy(x => x.Id)
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .ToListAsync(cancellationToken);

        var items = bookings
            .Select(MapToDto)
            .ToList();

        return new PagedResult<BookingDto>(
            items,
            criteria.Page,
            criteria.PageSize,
            totalCount);
    }

    private static BookingDto MapToDto(Booking booking)
    {
        return new BookingDto(
            booking.Id.Value,
            booking.ResourceId.Value,
            new CustomerDto(
                booking.Customer.Name,
                booking.Customer.Email.Value),
            booking.Range.Start,
            booking.Range.End,
            booking.Status.ToString(),
            booking.CreatedAt,
            booking.ConfirmedAt,
            booking.CancelledAt,
            booking.CancellationReason);
    }
}