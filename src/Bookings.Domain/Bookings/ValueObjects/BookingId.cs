using Bookings.Domain.Common;

namespace Bookings.Domain.Bookings.ValueObjects;

public sealed record BookingId
{
    public Guid Value { get; }

    public BookingId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new DomainException(
                "booking.invalid_id",
                "Booking ID cannot be empty.");
        }

        Value = value;
    }

    public static BookingId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}