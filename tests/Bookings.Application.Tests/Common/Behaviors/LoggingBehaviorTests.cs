using Bookings.Application.Bookings.Commands.CreateBooking;
using Bookings.Application.Common.Behaviors;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Bookings.Application.Tests.Common.Behaviors;

public class LoggingBehaviorTests
{
    private readonly LoggingBehavior<CreateBookingCommand, Guid>
        _behavior = new(
            NullLogger<LoggingBehavior<CreateBookingCommand, Guid>>
                .Instance);

    [Fact]
    public async Task Handle_ShouldReturnNextResponse()
    {
        var expectedId = Guid.NewGuid();
        var nextCalls = 0;

        var result = await _behavior.Handle(
            CreateCommand(),
            _ =>
            {
                nextCalls++;
                return Task.FromResult(expectedId);
            },
            CancellationToken.None);

        Assert.Equal(expectedId, result);
        Assert.Equal(1, nextCalls);
    }

    [Fact]
    public async Task Handle_WhenNextFails_ShouldPropagateException()
    {
        var expectedException =
            new InvalidOperationException("Test error");

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _behavior.Handle(
                    CreateCommand(),
                    _ => Task.FromException<Guid>(expectedException),
                    CancellationToken.None));

        Assert.Same(expectedException, exception);
    }

    private static CreateBookingCommand CreateCommand()
    {
        var now = new DateTimeOffset(
            2030, 1, 1, 9, 0, 0, TimeSpan.Zero);

        return new CreateBookingCommand(
            "Room-A",
            "Test Customer",
            "test@example.com",
            now.AddHours(1),
            now.AddHours(2));
    }
}