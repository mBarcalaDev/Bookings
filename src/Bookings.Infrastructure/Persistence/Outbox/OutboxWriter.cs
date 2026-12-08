using System.Text.Json;
using Bookings.Application.Bookings.Events;
using Bookings.Application.Bookings.Interfaces;
using Bookings.Contracts.Events;

namespace Bookings.Infrastructure.Persistence.Outbox;

public sealed class OutboxWriter : IOutboxWriter
{
    private readonly BookingsDbContext _context;

    internal static readonly JsonSerializerOptions SerializerOptions =
        new(JsonSerializerDefaults.Web);

    public OutboxWriter(BookingsDbContext context)
    {
        _context = context;
    }

    public void EnqueueConfirmed(BookingIntegrationData data)
    {
        var integrationEvent = new BookingConfirmedV1(
            data.EventId,
            data.OccurredAtUtc,
            data.CorrelationId,
            data.BookingId,
            data.ResourceId,
            data.Start,
            data.End,
            data.CustomerEmail);

        Enqueue(
            integrationEvent.EventId,
            integrationEvent.OccurredAtUtc,
            integrationEvent);
    }

    public void EnqueueCancelled(
        BookingIntegrationData data,
        string? reason)
    {
        var integrationEvent = new BookingCancelledV1(
            data.EventId,
            data.OccurredAtUtc,
            data.CorrelationId,
            data.BookingId,
            data.ResourceId,
            data.Start,
            data.End,
            data.CustomerEmail,
            reason);

        Enqueue(
            integrationEvent.EventId,
            integrationEvent.OccurredAtUtc,
            integrationEvent);
    }

    private void Enqueue<T>(
        Guid eventId,
        DateTimeOffset occurredAtUtc,
        T integrationEvent)
    {
        var payload = JsonSerializer.Serialize(
            integrationEvent,
            SerializerOptions);

        var message = new OutboxMessage(
            eventId,
            typeof(T).Name,
            payload,
            occurredAtUtc);

        _context.OutboxMessages.Add(message);
    }
}