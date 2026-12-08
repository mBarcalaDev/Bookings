using Bookings.Domain.Common;
using MediatR;

namespace Bookings.Application.Common.Events;

public sealed record DomainEventNotification<TEvent>(
    TEvent DomainEvent
) : INotification
    where TEvent : IDomainEvent;