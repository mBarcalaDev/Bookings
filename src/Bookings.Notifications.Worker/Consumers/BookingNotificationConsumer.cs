using Bookings.Contracts.Events;
using Bookings.Notifications.Worker.Persistence;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace Bookings.Notifications.Worker.Consumers;

public sealed class BookingNotificationConsumer :
    IConsumer<BookingConfirmedV1>,
    IConsumer<BookingCancelledV1>
{
    private readonly NotificationStore _store;
    private readonly ILogger<BookingNotificationConsumer> _logger;

    public BookingNotificationConsumer(
        NotificationStore store,
        ILogger<BookingNotificationConsumer> logger)
    {
        _store = store;
        _logger = logger;
    }

    public Task Consume(
        ConsumeContext<BookingConfirmedV1> context)
    {
        var message = context.Message;

        return RecordNotificationAsync(
            message.EventId,
            nameof(BookingConfirmedV1),
            message.BookingId,
            message.CustomerEmail,
            message.CorrelationId,
            message.OccurredAtUtc,
            null,
            context.CancellationToken);
    }

    public Task Consume(
        ConsumeContext<BookingCancelledV1> context)
    {
        var message = context.Message;

        return RecordNotificationAsync(
            message.EventId,
            nameof(BookingCancelledV1),
            message.BookingId,
            message.CustomerEmail,
            message.CorrelationId,
            message.OccurredAtUtc,
            message.Reason,
            context.CancellationToken);
    }

    private async Task RecordNotificationAsync(
        Guid eventId,
        string eventType,
        Guid bookingId,
        string customerEmail,
        string correlationId,
        DateTimeOffset occurredAtUtc,
        string? reason,
        CancellationToken cancellationToken)
    {
        var inserted = await _store.RecordAsync(
            eventId,
            eventType,
            bookingId,
            customerEmail,
            correlationId,
            occurredAtUtc,
            reason,
            cancellationToken);

        if (!inserted)
        {
            _logger.LogInformation(
                "Duplicate event {EventId} ignored. CorrelationId {CorrelationId}",
                eventId,
                correlationId);

            return;
        }

        _logger.LogInformation(
            "Notification registered for booking {BookingId}. Event {EventType}, EventId {EventId}, CorrelationId {CorrelationId}",
            bookingId,
            eventType,
            eventId,
            correlationId);
    }
}