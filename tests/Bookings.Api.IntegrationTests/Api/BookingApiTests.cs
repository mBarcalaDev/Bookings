using System.Net;
using System.Net.Http.Json;
using Bookings.Api.IntegrationTests.Fixtures;
using Bookings.Application.Bookings.DTOs;
using Bookings.Contracts.Events;
using Bookings.Contracts.Messaging;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.RabbitMq;
using Xunit;

namespace Bookings.Api.IntegrationTests.Api;

public class BookingApiTests
    : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _fixture;

    public BookingApiTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task ConfirmBooking_ShouldPublishIntegrationEvent()
    {
        await using var rabbit = new RabbitMqBuilder()
            .WithImage("rabbitmq:4.2-management")
            .WithUsername("bookings")
            .WithPassword("bookings")
            .Build();

        await rabbit.StartAsync();

        var rabbitAddress = new Uri(
            rabbit.GetConnectionString());

        await using var dbContext =
            _fixture.CreateContext();

        var connectionString =
            dbContext.Database.GetConnectionString()!;

        var receivedEvent =
            new TaskCompletionSource<BookingConfirmedV1>(
                TaskCreationOptions.RunContinuationsAsynchronously);

        var bus = Bus.Factory.CreateUsingRabbitMq(cfg =>
        {
            var address = new UriBuilder(
                "rabbitmq",
                rabbitAddress.Host,
                rabbitAddress.Port,
                "/").Uri;

            cfg.Host(address, host =>
            {
                host.Username("bookings");
                host.Password("bookings");
            });

            cfg.ReceiveEndpoint(
                NotificationQueue.Name,
                endpoint =>
                {
                    endpoint.ConfigureConsumeTopology = false;

                    endpoint.Handler<BookingConfirmedV1>(
                        context =>
                        {
                            receivedEvent.TrySetResult(
                                context.Message);

                            return Task.CompletedTask;
                        });
                });
        });

        using var timeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(60));

        await bus.StartAsync(timeout.Token);

        try
        {
            await using var factory = new BookingsApiFactory(
                connectionString,
                rabbitAddress.Host,
                rabbitAddress.Port);

            using var client = factory.CreateClient();

            var configuration = factory.Services
                .GetRequiredService<IConfiguration>();

            Assert.Equal(
                connectionString,
                configuration.GetConnectionString("Bookings"));

            Assert.Equal(
                rabbitAddress.Port,
                configuration.GetValue<int>("RabbitMq:Port"));

            client.DefaultRequestHeaders.Add(
                "X-Correlation-Id",
                "integration-confirmation");

            var resourceId = $"Room-{Guid.NewGuid():N}";

            var start = DateTimeOffset.UtcNow.AddDays(1);

            var request = new
            {
                resourceId,
                customer = new
                {
                    name = "Test Customer",
                    email = "test@example.com"
                },
                start,
                end = start.AddHours(1)
            };

            using var createResponse =
                await client.PostAsJsonAsync(
                    "/api/bookings",
                    request,
                    timeout.Token);

            Assert.Equal(
                HttpStatusCode.Created,
                createResponse.StatusCode);

            Assert.NotNull(
                createResponse.Headers.Location);

            var created = await client
                .GetFromJsonAsync<BookingDto>(
                    createResponse.Headers.Location!,
                    timeout.Token);

            Assert.NotNull(created);
            Assert.Equal("Pending", created.Status);

            using var confirmResponse =
                await client.PostAsync(
                    $"/api/bookings/{created.Id}/confirm",
                    null,
                    timeout.Token);

            Assert.Equal(
                HttpStatusCode.OK,
                confirmResponse.StatusCode);

            Assert.Equal(
                "integration-confirmation",
                confirmResponse.Headers
                    .GetValues("X-Correlation-Id")
                    .Single());

            var confirmed = await client
                .GetFromJsonAsync<BookingDto>(
                    $"/api/bookings/{created.Id}",
                    timeout.Token);

            Assert.NotNull(confirmed);
            Assert.Equal("Confirmed", confirmed.Status);
            Assert.NotNull(confirmed.ConfirmedAt);

            var integrationEvent =
                await receivedEvent.Task.WaitAsync(
                    timeout.Token);

            Assert.Equal(
                created.Id,
                integrationEvent.BookingId);

            Assert.Equal(
                resourceId,
                integrationEvent.ResourceId);

            Assert.Equal(
                "test@example.com",
                integrationEvent.CustomerEmail);

            Assert.Equal(
                "integration-confirmation",
                integrationEvent.CorrelationId);

            Assert.NotEqual(
                Guid.Empty,
                integrationEvent.EventId);
        }
        finally
        {
            await bus.StopAsync();
        }
    }
}