using Bookings.Application.Common.Interfaces;
using Bookings.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Bookings.Domain.Bookings;
using Bookings.Infrastructure.Events;

namespace Bookings.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly BookingsDbContext _context;
    private readonly DomainEventDispatcher _dispatcher;

    public UnitOfWork(
        BookingsDbContext context,
        DomainEventDispatcher dispatcher)
    {
        _context = context;
        _dispatcher = dispatcher;
    }

    public async Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var aggregates = _context.ChangeTracker
                .Entries<Booking>()
                .Select(entry => entry.Entity)
                .Where(booking => booking.DomainEvents.Count > 0)
                .ToArray();

            var domainEvents = aggregates
                .SelectMany(booking => booking.DomainEvents)
                .ToArray();

            foreach (var domainEvent in domainEvents)
            {
                await _dispatcher.DispatchAsync(
                    domainEvent,
                    cancellationToken);
            }

            var result = await _context.SaveChangesAsync(
                cancellationToken);

            foreach (var aggregate in aggregates)
            {
                aggregate.ClearDomainEvents();
            }

            return result;
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new DomainException(
                "booking.concurrent_update",
                "The booking has been modified by another operation.");
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException postgres &&
                  postgres.SqlState == PostgresErrorCodes.ExclusionViolation &&
                  postgres.ConstraintName == "ex_bookings_confirmed_overlap")
        {
            throw new DomainException(
                "booking.overlap",
                "The booking overlaps with another confirmed booking.");
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException postgres &&
                  postgres.SqlState == PostgresErrorCodes.DeadlockDetected)
        {
            throw new DomainException(
                "booking.concurrent_update",
                "A concurrent operation prevented the booking from being saved.");
        }
    }
}