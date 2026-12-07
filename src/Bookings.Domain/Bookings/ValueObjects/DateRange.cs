using Bookings.Domain.Common;

namespace Bookings.Domain.Bookings.ValueObjects;

public sealed record DateRange
{
    public DateTimeOffset Start { get; }
    public DateTimeOffset End { get; }

    public DateRange(DateTimeOffset start, DateTimeOffset end)
    {
        if (start >= end)
        {
            throw new DomainException(
                "booking.invalid_date_range",
                "Start date must be before end date.");
        }

        Start = start.ToUniversalTime();
        End = end.ToUniversalTime();
    }

    public bool Overlaps(DateRange other)
    {
        return Start < other.End && other.Start < End;
    }
}