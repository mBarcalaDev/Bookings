namespace Bookings.Application.Common.Exceptions;

public sealed class BookingNotFoundException : Exception
{
    public string Code => "booking.not_found";

    public BookingNotFoundException(Guid bookingId)
        : base($"Booking '{bookingId}' was not found.")
    {
    }
}