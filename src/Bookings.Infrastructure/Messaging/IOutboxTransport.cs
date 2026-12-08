using Bookings.Infrastructure.Persistence.Outbox;

namespace Bookings.Infrastructure.Messaging;

public interface IOutboxTransport
{
    Task PublishAsync(
        OutboxMessage message,
        CancellationToken cancellationToken);
}