using System.Text.Json;
using Bookings.Contracts.Events;
using Bookings.Contracts.Messaging;
using Bookings.Infrastructure.Persistence.Outbox;
using MassTransit;

namespace Bookings.Infrastructure.Messaging;

public sealed class RabbitMqOutboxTransport : IOutboxTransport
{
    private readonly ISendEndpointProvider _endpointProvider;

    public RabbitMqOutboxTransport(
        ISendEndpointProvider endpointProvider)
    {
        _endpointProvider = endpointProvider;
    }

    public async Task PublishAsync(
        OutboxMessage message,
        CancellationToken cancellationToken)
    {
        var endpoint = await _endpointProvider
            .GetSendEndpoint(
                new Uri($"queue:{NotificationQueue.Name}"))
            .WaitAsync(cancellationToken);

        switch (message.Type)
        {
            case nameof(BookingConfirmedV1):
            {
                var integrationEvent =
                    Deserialize<BookingConfirmedV1>(message.Payload);

                await endpoint.Send(
                    integrationEvent,
                    context =>
                    {
                        context.MessageId = integrationEvent.EventId;
                        context.Headers.Set(
                            "X-Correlation-Id",
                            integrationEvent.CorrelationId);
                    },
                    cancellationToken);

                break;
            }

            case nameof(BookingCancelledV1):
            {
                var integrationEvent =
                    Deserialize<BookingCancelledV1>(message.Payload);

                await endpoint.Send(
                    integrationEvent,
                    context =>
                    {
                        context.MessageId = integrationEvent.EventId;
                        context.Headers.Set(
                            "X-Correlation-Id",
                            integrationEvent.CorrelationId);
                    },
                    cancellationToken);

                break;
            }

            default:
                throw new InvalidOperationException(
                    $"Unsupported integration event: {message.Type}");
        }
    }

    private static T Deserialize<T>(string payload)
        where T : class
    {
        return JsonSerializer.Deserialize<T>(
                   payload,
                   OutboxWriter.SerializerOptions)
               ?? throw new InvalidOperationException(
                   $"Unable to deserialize {typeof(T).Name}");
    }
}