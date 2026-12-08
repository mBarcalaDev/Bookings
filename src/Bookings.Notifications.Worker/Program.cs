using Bookings.Contracts.Messaging;
using Bookings.Notifications.Worker.Consumers;
using Bookings.Notifications.Worker.Persistence;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;

var builder = Host.CreateApplicationBuilder(args);

var connectionString =
    builder.Configuration.GetConnectionString("Notifications")
    ?? throw new InvalidOperationException(
        "Notifications connection string is missing.");

builder.Services.AddSingleton<NpgsqlDataSource>(_ =>
    NpgsqlDataSource.Create(connectionString));

builder.Services.AddSingleton<NotificationStore>();

builder.Services.AddMassTransit(configuration =>
{
    configuration.AddConsumer<BookingNotificationConsumer>();

    configuration.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(
            builder.Configuration["RabbitMq:Host"] ?? "localhost",
            "/",
            rabbit =>
            {
                rabbit.Username(
                    builder.Configuration["RabbitMq:Username"]
                    ?? throw new InvalidOperationException(
                        "RabbitMQ username is missing."));

                rabbit.Password(
                    builder.Configuration["RabbitMq:Password"]
                    ?? throw new InvalidOperationException(
                        "RabbitMQ password is missing."));
            });

        cfg.ReceiveEndpoint(NotificationQueue.Name, endpoint =>
        {
            endpoint.Durable = true;
            endpoint.AutoDelete = false;

            endpoint.ConfigureConsumeTopology = false;

            endpoint.UseMessageRetry(retry =>
                retry.Intervals(
                    TimeSpan.FromSeconds(1),
                    TimeSpan.FromSeconds(3),
                    TimeSpan.FromSeconds(5)));

            endpoint.ConfigureConsumer<
                BookingNotificationConsumer>(context);
        });
    });
});

using var host = builder.Build();

var store = host.Services.GetRequiredService<NotificationStore>();

await store.InitializeAsync();

await host.RunAsync();