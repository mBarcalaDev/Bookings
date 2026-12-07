using Bookings.Domain.Common;

namespace Bookings.Domain.Bookings.ValueObjects;

public sealed record ResourceId
{
    public string Value { get; }

    public ResourceId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException(
                "booking.invalid_resource_id",
                "Resource ID cannot be empty.");
        }

        Value = value.Trim();
    }

    public override string ToString() => Value;
}