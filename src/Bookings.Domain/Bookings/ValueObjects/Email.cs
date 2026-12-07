using System.Net.Mail;
using Bookings.Domain.Common;

namespace Bookings.Domain.Bookings.ValueObjects;

public sealed record Email
{
    public string Value { get; }

    public Email(string value)
    {
        var normalizedValue = value?.Trim();

        if (string.IsNullOrWhiteSpace(normalizedValue) ||
            !MailAddress.TryCreate(normalizedValue, out var address) ||
            address.Address != normalizedValue)
        {
            throw new DomainException(
                "customer.invalid_email",
                "Customer email is invalid.");
        }

        Value = normalizedValue;
    }

    public override string ToString() => Value;
}