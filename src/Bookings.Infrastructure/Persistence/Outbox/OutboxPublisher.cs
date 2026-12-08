using Bookings.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Bookings.Infrastructure.Persistence.Outbox;

public sealed class OutboxPublisher
{
    private readonly BookingsDbContext _context;
    private readonly IOutboxTransport _transport;
    private readonly TimeProvider _clock;
    private readonly ILogger<OutboxPublisher> _logger;

    public OutboxPublisher(
        BookingsDbContext context,
        IOutboxTransport transport,
        TimeProvider clock,
        ILogger<OutboxPublisher> logger)
    {
        _context = context;
        _transport = transport;
        _clock = clock;
        _logger = logger;
    }

    public async Task<bool> PublishNextAsync(
        CancellationToken cancellationToken)
    {
        var now = _clock.GetUtcNow();

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                cancellationToken);

        var messages = await _context.OutboxMessages
            .FromSqlInterpolated($"""
                SELECT *
                FROM outbox_messages
                WHERE processed_at_utc IS NULL
                  AND next_attempt_at_utc <= {now}
                ORDER BY occurred_at_utc, id
                LIMIT 1
                FOR UPDATE SKIP LOCKED
                """)
            .ToListAsync(cancellationToken);

        var message = messages.SingleOrDefault();

        if (message is null)
        {
            await transaction.CommitAsync(cancellationToken);
            return false;
        }

        using var timeout =
            CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);

        timeout.CancelAfter(TimeSpan.FromSeconds(10));

        try
        {
            await _transport.PublishAsync(
                message,
                timeout.Token);

            message.MarkAsProcessed(
                _clock.GetUtcNow());
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            message.RegisterFailure(
                exception.GetType().Name,
                _clock.GetUtcNow());

            _logger.LogWarning(
                "Outbox message {EventId} failed. Attempt {Attempt}. Error {ErrorType}",
                message.Id,
                message.Attempts,
                exception.GetType().Name);
        }

        await _context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        if (message.ProcessedAtUtc.HasValue)
        {
            _logger.LogInformation(
                "Outbox message {EventId} of type {EventType} published",
                message.Id,
                message.Type);
        }

        return true;
    }
}