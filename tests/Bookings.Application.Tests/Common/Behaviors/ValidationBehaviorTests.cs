using Bookings.Application.Bookings.Commands.CreateBooking;
using Bookings.Application.Common.Behaviors;
using Bookings.Application.Tests.TestDoubles;
using FluentValidation;
using Xunit;

namespace Bookings.Application.Tests.Common.Behaviors;

public class ValidationBehaviorTests
{
    private static readonly DateTimeOffset Now =
        new(2030, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly TimeProvider _clock =
        new FixedTimeProvider(Now);

    [Fact]
    public async Task Handle_WithValidRequest_ShouldExecuteNext()
    {
        var validator = new CreateBookingCommandValidator(_clock);

        var behavior =
            new ValidationBehavior<CreateBookingCommand, Guid>(
                new[] { validator });

        var expectedId = Guid.NewGuid();
        var nextCalls = 0;

        var result = await behavior.Handle(
            CreateValidCommand(),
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
    public async Task Handle_WithInvalidRequest_ShouldNotExecuteNext()
    {
        var validator = new CreateBookingCommandValidator(_clock);

        var behavior =
            new ValidationBehavior<CreateBookingCommand, Guid>(
                new[] { validator });

        var command = CreateValidCommand() with
        {
            ResourceId = "",
            CustomerName = "",
            CustomerEmail = "invalid",
            Start = Now.AddHours(-1),
            End = Now.AddHours(-2)
        };

        var nextCalls = 0;

        var exception =
            await Assert.ThrowsAsync<ValidationException>(() =>
                behavior.Handle(
                    command,
                    _ =>
                    {
                        nextCalls++;
                        return Task.FromResult(Guid.NewGuid());
                    },
                    CancellationToken.None));

        Assert.Equal(0, nextCalls);

        Assert.Equal(5, exception.Errors.Count());

        Assert.Contains(exception.Errors,
            error => error.PropertyName == "ResourceId");

        Assert.Contains(exception.Errors,
            error => error.PropertyName == "CustomerName");

        Assert.Contains(exception.Errors,
            error => error.PropertyName == "CustomerEmail");

        Assert.Contains(exception.Errors,
            error => error.ErrorCode == "booking.start_in_past");

        Assert.Contains(exception.Errors,
            error => error.ErrorCode == "booking.invalid_date_range");
    }

    [Fact]
    public async Task Handle_WithoutValidators_ShouldExecuteNext()
    {
        var behavior =
            new ValidationBehavior<CreateBookingCommand, Guid>(
                Array.Empty<IValidator<CreateBookingCommand>>());

        var expectedId = Guid.NewGuid();

        var result = await behavior.Handle(
            CreateValidCommand(),
            _ => Task.FromResult(expectedId),
            CancellationToken.None);

        Assert.Equal(expectedId, result);
    }

    private static CreateBookingCommand CreateValidCommand()
    {
        return new CreateBookingCommand(
            "Room-A",
            "Test Customer",
            "test@example.com",
            Now.AddHours(1),
            Now.AddHours(2));
    }
}