using Bookings.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Bookings.Api.Health;

public sealed class PostgresHealthCheck : IHealthCheck
{
    private readonly BookingsDbContext _context;

    public PostgresHealthCheck(
        BookingsDbContext context)
    {
        _context = context;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await _context.Database
                .CanConnectAsync(cancellationToken);

            return canConnect
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy(
                    "PostgreSQL is unavailable.");
        }
        catch (Exception exception)
            when (exception is not OperationCanceledException)
        {
            return HealthCheckResult.Unhealthy(
                "PostgreSQL is unavailable.");
        }
    }
}