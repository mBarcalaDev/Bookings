using System.Linq.Expressions;
using Bookings.Domain.Bookings.ValueObjects;

namespace Bookings.Domain.Bookings.Specifications;

public sealed class ConfirmedOverlappingBookingSpec
{
    private readonly ResourceId _resourceId;
    private readonly DateRange _range;
    private readonly BookingId _excludeId;

    public ConfirmedOverlappingBookingSpec(
        ResourceId resourceId,
        DateRange range,
        BookingId excludeId)
    {
        _resourceId = resourceId;
        _range = range;
        _excludeId = excludeId;
    }

    public Expression<Func<Booking, bool>> ToExpression()
    {
        return booking =>
            booking.ResourceId == _resourceId &&
            booking.Status == BookingStatus.Confirmed &&
            booking.Id != _excludeId &&
            booking.Range.Start < _range.End &&
            _range.Start < booking.Range.End;
    }
}