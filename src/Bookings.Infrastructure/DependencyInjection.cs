using Bookings.Application.Bookings.Interfaces;
using Bookings.Application.Common.Interfaces;
using Bookings.Infrastructure.Persistence;
using Bookings.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Bookings.Infrastructure.Events;
using Bookings.Infrastructure.Persistence.Outbox;

namespace Bookings.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<BookingsDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IBookingRepository, BookingRepository>();

        services.AddScoped<
            IBookingReadRepository,
            BookingReadRepository>();
        
        services.AddScoped<IOutboxWriter, OutboxWriter>();

        services.AddScoped<DomainEventDispatcher>();
        
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        
        
        
        return services;
    }
}