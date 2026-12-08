using Bookings.Domain.Bookings;
using Microsoft.EntityFrameworkCore;
using Bookings.Infrastructure.Persistence.Outbox;

namespace Bookings.Infrastructure.Persistence;

public sealed class BookingsDbContext : DbContext
{
    public BookingsDbContext(
        DbContextOptions<BookingsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<OutboxMessage> OutboxMessages =>
        Set<OutboxMessage>();
    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(BookingsDbContext).Assembly);
    }
}