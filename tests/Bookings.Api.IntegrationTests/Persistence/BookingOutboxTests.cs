using System.Text.Json;
using Bookings.Api.IntegrationTests.Fixtures;
using Bookings.Application.Common.Interfaces;
using Bookings.Application.Common.Models;
using Bookings.Contracts.Events;
using Bookings.Domain.Bookings;
using Bookings.Domain.Bookings.ValueObjects;
using Bookings.Domain.Common;
using Bookings.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Bookings.Api.IntegrationTests.Persistence;

public class BookingOutboxTests
    : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _fixture;

    private static readonly DateTimeOffset Now =
        new(2030, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private static readonly TimeProvider Clock =
        new FixedTimeProvider();

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public BookingOutboxTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task ConfirmBooking_ShouldPersistIntegrationEvent()
    {
        var booking = CreateBooking(
            Guid.NewGuid().ToString());

        await using var scope = _fixture.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<BookingsDbContext>();

        var unitOfWork = scope.ServiceProvider
            .GetRequiredService<IUnitOfWork>();

        var correlation = scope.ServiceProvider
            .GetRequiredService<CorrelationContext>();

        correlation.CorrelationId = "test-confirmation";

        context.Bookings.Add(booking);

        await unitOfWork.SaveChangesAsync();

        booking.Confirm(false, Clock);

        var eventId = Assert.Single(booking.DomainEvents).EventId;

        await unitOfWork.SaveChangesAsync();

        await using var verification = _fixture.CreateContext();

        var message = await verification.OutboxMessages
            .SingleAsync(x => x.Id == eventId);

        var persistedBooking = await verification.Bookings
            .SingleAsync(x => x.Id == booking.Id);

        Assert.Equal(
            BookingStatus.Confirmed,
            persistedBooking.Status);

        Assert.Equal("BookingConfirmedV1", message.Type);
        Assert.Null(message.ProcessedAtUtc);
        Assert.Equal(0, message.Attempts);

        var integrationEvent =
            JsonSerializer.Deserialize<BookingConfirmedV1>(
                message.Payload,
                JsonOptions);

        Assert.NotNull(integrationEvent);
        Assert.Equal(eventId, integrationEvent.EventId);
        Assert.Equal(booking.Id.Value, integrationEvent.BookingId);
        Assert.Equal(
            booking.ResourceId.Value,
            integrationEvent.ResourceId);
        Assert.Equal("test-confirmation", integrationEvent.CorrelationId);
        Assert.Equal("test@example.com", integrationEvent.CustomerEmail);
        Assert.Equal(booking.Range.Start, integrationEvent.Start);
        Assert.Equal(booking.Range.End, integrationEvent.End);
        Assert.Equal(Now, integrationEvent.OccurredAtUtc);

        Assert.Empty(booking.DomainEvents);
    }

    [Fact]
    public async Task CancelBooking_ShouldPersistIntegrationEvent()
    {
        var booking = CreateBooking(
            Guid.NewGuid().ToString());

        await using var scope = _fixture.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<BookingsDbContext>();

        var unitOfWork = scope.ServiceProvider
            .GetRequiredService<IUnitOfWork>();

        context.Bookings.Add(booking);

        await unitOfWork.SaveChangesAsync();

        booking.Cancel("Change of plans", Clock);

        var eventId = Assert.Single(booking.DomainEvents).EventId;

        await unitOfWork.SaveChangesAsync();

        await using var verification = _fixture.CreateContext();

        var message = await verification.OutboxMessages
            .SingleAsync(x => x.Id == eventId);

        var persistedBooking = await verification.Bookings
            .SingleAsync(x => x.Id == booking.Id);

        Assert.Equal(
            BookingStatus.Cancelled,
            persistedBooking.Status);

        Assert.Equal("BookingCancelledV1", message.Type);

        var integrationEvent =
            JsonSerializer.Deserialize<BookingCancelledV1>(
                message.Payload,
                JsonOptions);

        Assert.NotNull(integrationEvent);
        Assert.Equal(eventId, integrationEvent.EventId);
        Assert.Equal(booking.Id.Value, integrationEvent.BookingId);
        Assert.Equal("Change of plans", integrationEvent.Reason);
        Assert.Null(message.ProcessedAtUtc);
        Assert.Empty(booking.DomainEvents);
    }

    [Fact]
    public async Task FailedConfirmation_ShouldNotPersistOutboxMessage()
    {
        var resourceId = Guid.NewGuid().ToString();

        var existing = CreateBooking(resourceId);
        var pending = CreateBooking(resourceId);

        existing.Confirm(false, Clock);

        await using (var setup = _fixture.CreateContext())
        {
            setup.Bookings.AddRange(existing, pending);

            await setup.SaveChangesAsync();
        }

        await using var scope = _fixture.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<BookingsDbContext>();

        var unitOfWork = scope.ServiceProvider
            .GetRequiredService<IUnitOfWork>();

        var booking = await context.Bookings
            .SingleAsync(x => x.Id == pending.Id);

        booking.Confirm(false, Clock);

        var eventId = Assert.Single(booking.DomainEvents).EventId;

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => unitOfWork.SaveChangesAsync());

        Assert.Equal("booking.overlap", exception.Code);

        await using var verification = _fixture.CreateContext();

        var persistedBooking = await verification.Bookings
            .SingleAsync(x => x.Id == pending.Id);

        Assert.Equal(
            BookingStatus.Pending,
            persistedBooking.Status);

        Assert.False(
            await verification.OutboxMessages
                .AnyAsync(x => x.Id == eventId));
    }

    private static Booking CreateBooking(string resourceId)
    {
        return Booking.Create(
            new ResourceId(resourceId),
            new Customer(
                "Test Customer",
                new Email("test@example.com")),
            new DateRange(
                Now.AddHours(1),
                Now.AddHours(2)),
            Clock);
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}