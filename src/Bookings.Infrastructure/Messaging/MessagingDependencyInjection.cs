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
        string password)
    {
        services.AddMassTransit(configuration =>
        {
            configuration.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(host, "/", rabbit =>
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