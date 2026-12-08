using Bookings.Application.Bookings.Events;

namespace Bookings.Application.Bookings.Interfaces;

public interface IOutboxWriter
{
    void EnqueueConfirmed(BookingIntegrationData data);

    void EnqueueCancelled(
        BookingIntegrationData data,
        string? reason);
}