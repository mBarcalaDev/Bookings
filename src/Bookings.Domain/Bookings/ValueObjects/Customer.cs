using Bookings.Domain.Common;

namespace Bookings.Domain.Bookings.ValueObjects;

public sealed record Customer
{
    public string Name { get; }
    public Email Email { get; }

    public Customer(string name, Email email)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException(
                "customer.invalid_name",
                "Customer name is required.");
        }

        var normalizedName = name.Trim();

        if (normalizedName.Length > 100)
        {
            throw new DomainException(
                "customer.invalid_name",
                "Customer name cannot exceed 100 characters.");
        }

        if (email is null)
        {
            throw new DomainException(
                "customer.invalid_email",
                "Customer email is required.");
        }

        Name = normalizedName;
        Email = email;
    }
}