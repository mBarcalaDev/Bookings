using Bookings.Domain.Bookings.ValueObjects;
using Bookings.Domain.Common;
using Xunit;

namespace Bookings.Domain.Tests.ValueObjects;

public class DateRangeTests
{
    private static readonly DateTimeOffset BaseDate =
        new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_WithValidDates_ShouldCreateDateRange()
    {
        var start = BaseDate.AddHours(10);
        var end = BaseDate.AddHours(11);

        var range = new DateRange(start, end);

        Assert.Equal(start, range.Start);
        Assert.Equal(end, range.End);
    }

    [Theory]
    [InlineData(10, 10)]
    [InlineData(11, 10)]
    public void Create_WithInvalidDates_ShouldThrowDomainException(
        int start, int end)
    {
        var exception = Assert.Throws<DomainException>(() =>
            new DateRange(
                BaseDate.AddHours(start),
                BaseDate.AddHours(end)));

        Assert.Equal("booking.invalid_date_range", exception.Code);
    }

    [Theory]
    [InlineData(9, 10, false)]
    [InlineData(11, 12, false)]
    [InlineData(12, 13, false)]
    [InlineData(9.5, 10.5, true)]
    [InlineData(10.5, 11.5, true)]
    [InlineData(10, 11, true)]
    [InlineData(9, 12, true)]
    [InlineData(10.25, 10.75, true)]
    public void Overlaps_ShouldReturnExpectedResult(
        double start, double end, bool expected)
    {
        var range = new DateRange(
            BaseDate.AddHours(10),
            BaseDate.AddHours(11));

        var other = new DateRange(
            BaseDate.AddHours(start),
            BaseDate.AddHours(end));

        Assert.Equal(expected, range.Overlaps(other));
        Assert.Equal(expected, other.Overlaps(range));
    }

    [Fact]
    public void Create_WithDifferentOffset_ShouldStoreUtc()
    {
        var start = new DateTimeOffset(
            2030, 1, 1, 10, 0, 0, TimeSpan.FromHours(2));

        var range = new DateRange(start, start.AddHours(1));

        Assert.Equal(TimeSpan.Zero, range.Start.Offset);
        Assert.Equal(TimeSpan.Zero, range.End.Offset);
        Assert.Equal(8, range.Start.Hour);
        Assert.Equal(9, range.End.Hour);
    }
}