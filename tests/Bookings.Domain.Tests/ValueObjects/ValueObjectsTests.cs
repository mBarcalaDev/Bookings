using Bookings.Domain.Bookings.ValueObjects;
using Bookings.Domain.Common;
using Xunit;

namespace Bookings.Domain.Tests.ValueObjects;

public class ValueObjectsTests
{
    [Fact]
    public void BookingId_WithEmptyGuid_ShouldThrow()
    {
        Assert.Throws<DomainException>(() =>
            new BookingId(Guid.Empty));
    }

    [Fact]
    public void BookingId_WithSameValue_ShouldBeEqual()
    {
        var value = Guid.NewGuid();

        Assert.Equal(
            new BookingId(value),
            new BookingId(value));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ResourceId_WithInvalidValue_ShouldThrow(string value)
    {
        Assert.Throws<DomainException>(() =>
            new ResourceId(value));
    }

    [Fact]
    public void ResourceId_WithSameValue_ShouldBeEqual()
    {
        Assert.Equal(
            new ResourceId("Room-A"),
            new ResourceId("Room-A"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("test@")]
    [InlineData("@example.com")]
    public void Email_WithInvalidValue_ShouldThrow(string value)
    {
        Assert.Throws<DomainException>(() =>
            new Email(value));
    }

    [Fact]
    public void Email_WithValidValue_ShouldBeCreated()
    {
        var email = new Email("test@example.com");

        Assert.Equal("test@example.com", email.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Customer_WithInvalidName_ShouldThrow(string name)
    {
        var email = new Email("test@example.com");

        Assert.Throws<DomainException>(() =>
            new Customer(name, email));
    }

    [Fact]
    public void Customer_WithNameTooLong_ShouldThrow()
    {
        var email = new Email("test@example.com");

        Assert.Throws<DomainException>(() =>
            new Customer(new string('A', 101), email));
    }

    [Fact]
    public void Customer_WithMaximumNameLength_ShouldBeCreated()
    {
        var customer = new Customer(
            new string('A', 100),
            new Email("test@example.com"));

        Assert.Equal(100, customer.Name.Length);
    }

    [Fact]
    public void Customer_WithSameValues_ShouldBeEqual()
    {
        var first = new Customer(
            "Test Customer",
            new Email("test@example.com"));

        var second = new Customer(
            "Test Customer",
            new Email("test@example.com"));

        Assert.Equal(first, second);
    }
}