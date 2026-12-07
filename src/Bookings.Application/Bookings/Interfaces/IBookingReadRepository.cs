using Bookings.Application.Bookings.DTOs;
using Bookings.Application.Bookings.Queries;
using Bookings.Application.Common.Models;

namespace Bookings.Application.Bookings.Interfaces;

public interface IBookingReadRepository
{
    Task<BookingDto?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<PagedResult<BookingDto>> GetAsync(
        BookingSearchCriteria criteria,
        CancellationToken cancellationToken = default);
}