using Microsoft.Extensions.Diagnostics.HealthChecks;
using RabbitMQ.Client;

namespace Bookings.Api.Health;

public sealed class RabbitMqHealthCheck : IHealthCheck
{
    private readonly IConfiguration _configuration;

    public RabbitMqHealthCheck(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMq:Host"]
                       ?? "localhost",

            Port = _configuration.GetValue("RabbitMq:Port", 5672),

            UserName = _configuration["RabbitMq:Username"]!,

            Password = _configuration["RabbitMq:Password"]!,

            VirtualHost = "/",

            AutomaticRecoveryEnabled = false,

            RequestedConnectionTimeout = TimeSpan.FromSeconds(3)
        };

        using var timeout =
            CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);

        timeout.CancelAfter(TimeSpan.FromSeconds(5));

        try
        {
            await using var connection =
                await factory.CreateConnectionAsync(timeout.Token);

            return connection.IsOpen
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy(
                    "RabbitMQ connection is closed.");
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return HealthCheckResult.Unhealthy(
                "RabbitMQ is unavailable.");
        }
    }
}