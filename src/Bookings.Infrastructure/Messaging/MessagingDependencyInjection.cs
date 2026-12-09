using Bookings.Infrastructure.Persistence.Outbox;
using MassTransit;
using Microsoft.Extensions.DependencyInjection;

namespace Bookings.Infrastructure.Messaging;

public static class MessagingDependencyInjection
{
    public static IServiceCollection AddMessaging(
        this IServiceCollection services,
        string host,
        string username,
        string password,
        int port = 5672)
    {
        services.AddMassTransit(configuration =>
        {
            configuration.UsingRabbitMq((context, cfg) =>
            {
                var address = new UriBuilder(
                    "rabbitmq",
                    host,
                    port,
                    "/").Uri;

                cfg.Host(address, rabbit =>
                {
                    rabbit.Username(username);
                    rabbit.Password(password);
                });
            });
        });

        services.Configure<MassTransitHostOptions>(options =>
        {
            options.WaitUntilStarted = false;
        });

        services.AddScoped<
            IOutboxTransport,
            RabbitMqOutboxTransport>();

        services.AddScoped<OutboxPublisher>();

        services.AddHostedService<OutboxBackgroundService>();

        return services;
    }
}