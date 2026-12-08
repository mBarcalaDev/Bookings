using Bookings.Api.IntegrationTests.Fixtures;
using Bookings.Infrastructure.Messaging;
using Bookings.Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Bookings.Api.IntegrationTests.Persistence;

public class OutboxPublisherTests
    : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _fixture;

    public OutboxPublisherTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task PublishNext_WhenSuccessful_ShouldMarkAsProcessed()
    {
        var messageId = await CreateMessageAsync();

        await using var context = _fixture.CreateContext();

        var transport = new FakeOutboxTransport();

        var publisher = new OutboxPublisher(
            context,
            transport,
            TimeProvider.System,
            NullLogger<OutboxPublisher>.Instance);

        var result = await publisher.PublishNextAsync(
            CancellationToken.None);

        Assert.True(result);
        Assert.Equal(messageId, transport.PublishedEventId);

        await using var verification = _fixture.CreateContext();

        var message = await verification.OutboxMessages
            .SingleAsync(x => x.Id == messageId);

        Assert.NotNull(message.ProcessedAtUtc);
        Assert.Equal(0, message.Attempts);
        Assert.Null(message.LastError);
    }

    [Fact]
    public async Task PublishNext_WhenBrokerFails_ShouldScheduleRetry()
    {
        var messageId = await CreateMessageAsync();

        await using var context = _fixture.CreateContext();

        var transport = new FakeOutboxTransport
        {
            ShouldFail = true
        };

        var publisher = new OutboxPublisher(
            context,
            transport,
            TimeProvider.System,
            NullLogger<OutboxPublisher>.Instance);

        var result = await publisher.PublishNextAsync(
            CancellationToken.None);

        Assert.True(result);

        await using var verification = _fixture.CreateContext();

        var message = await verification.OutboxMessages
            .SingleAsync(x => x.Id == messageId);

        Assert.Null(message.ProcessedAtUtc);
        Assert.Equal(1, message.Attempts);
        Assert.NotNull(message.LastError);

        Assert.True(
            message.NextAttemptAtUtc > message.OccurredAtUtc);
    }

    private async Task<Guid> CreateMessageAsync()
    {
        await using var context = _fixture.CreateContext();

        await context.OutboxMessages.ExecuteDeleteAsync();

        var message = new OutboxMessage(
            Guid.NewGuid(),
            "BookingConfirmedV1",
            "{}",
            DateTimeOffset.UtcNow.AddMinutes(-1));

        context.OutboxMessages.Add(message);

        await context.SaveChangesAsync();

        return message.Id;
    }

    private sealed class FakeOutboxTransport
        : IOutboxTransport
    {
        public bool ShouldFail { get; init; }

        public Guid? PublishedEventId { get; private set; }

        public Task PublishAsync(
            OutboxMessage message,
            CancellationToken cancellationToken)
        {
            if (ShouldFail)
            {
                throw new InvalidOperationException(
                    "Broker unavailable");
            }

            PublishedEventId = message.Id;

            return Task.CompletedTask;
        }
    }
}