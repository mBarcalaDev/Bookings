using Bookings.Application.Common.Interfaces;
using Bookings.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Bookings.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly BookingsDbContext _context;

    public UnitOfWork(BookingsDbContext context)
    {
        _context = context;
    }

    public async Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.SaveChangesAsync(
                cancellationToken);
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