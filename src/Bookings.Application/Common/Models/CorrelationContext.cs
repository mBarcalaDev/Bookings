namespace Bookings.Application.Common.Models;

public sealed class CorrelationContext
{
    public string CorrelationId { get; set; } =
        Guid.NewGuid().ToString("D");
}