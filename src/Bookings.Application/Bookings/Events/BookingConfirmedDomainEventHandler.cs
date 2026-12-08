using Bookings.Application.Bookings.Interfaces;
using Bookings.Application.Common.Events;
using Bookings.Application.Common.Models;
using Bookings.Domain.Bookings.Events;
using MediatR;

namespace Bookings.Application.Bookings.Events;

public sealed class BookingConfirmedDomainEventHandler
    : INotificationHandler<
        DomainEventNotification<BookingConfirmed>>
{
    private readonly IOutboxWriter _outbox;
    private readonly CorrelationContext _correlation;

    public BookingConfirmedDomainEventHandler(
        IOutboxWriter outbox,
        CorrelationContext correlation)
    {
        _outbox = outbox;
        _correlation = correlation;
    }

    public Task Handle(
        DomainEventNotification<BookingConfirmed> notification,
        CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        var data = new BookingIntegrationData(
            domainEvent.EventId,
            domainEvent.OccurredAtUtc,
            _correlation.CorrelationId,
            domainEvent.BookingId.Value,
            domainEvent.ResourceId.Value,
            domainEvent.Range.Start,
            domainEvent.Range.End,
            domainEvent.CustomerEmail.Value);

        _outbox.EnqueueConfirmed(data);

        return Task.CompletedTask;
    }
}