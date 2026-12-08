using Bookings.Application.Common.Events;
using Bookings.Domain.Bookings.Events;
using Bookings.Domain.Common;
using MediatR;

namespace Bookings.Infrastructure.Events;

public sealed class DomainEventDispatcher
{
    private readonly IPublisher _publisher;

    public DomainEventDispatcher(IPublisher publisher)
    {
        _publisher = publisher;
    }

    public Task DispatchAsync(
        IDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
    {
        return domainEvent switch
        {
            BookingCreated created =>
                _publisher.Publish(
                    new DomainEventNotification<BookingCreated>(
                        created),
                    cancellationToken),

            BookingConfirmed confirmed =>
                _publisher.Publish(
                    new DomainEventNotification<BookingConfirmed>(
                        confirmed),
                    cancellationToken),

            BookingCancelled cancelled =>
                _publisher.Publish(
                    new DomainEventNotification<BookingCancelled>(
                        cancelled),
                    cancellationToken),

            _ => throw new InvalidOperationException(
                $"Unsupported domain event: {domainEvent.GetType().Name}")
        };
    }
}