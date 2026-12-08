using Bookings.Api.IntegrationTests.Fixtures;
using Bookings.Notifications.Worker.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace Bookings.Api.IntegrationTests.Notifications;

public class NotificationStoreTests
    : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _fixture;

    public NotificationStoreTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Record_WhenEventIsDuplicated_ShouldInsertOnlyOnce()
    {
        await using var context = _fixture.CreateContext();

        var connectionString =
            context.Database.GetConnectionString()!;

        await using var dataSource =
            NpgsqlDataSource.Create(connectionString);

        var store = new NotificationStore(dataSource);

        await store.InitializeAsync();

        var eventId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var occurredAtUtc = DateTimeOffset.UtcNow;

        var results = await Task.WhenAll(
            store.RecordAsync(
                eventId,
                "BookingConfirmedV1",
                bookingId,
                "test@example.com",
                "test-correlation",
                occurredAtUtc,
                null),
            store.RecordAsync(
                eventId,
                "BookingConfirmedV1",
                bookingId,
                "test@example.com",
                "test-correlation",
                occurredAtUtc,
                null));

        Assert.Single(results.Where(x => x));
        Assert.Single(results.Where(x => !x));

        await using var command = dataSource.CreateCommand("""
                                                           SELECT COUNT(*)
                                                           FROM notifications.records
                                                           WHERE event_id = @eventId
                                                           """);

        command.Parameters.AddWithValue("eventId", eventId);

        var count = await command.ExecuteScalarAsync();

        Assert.Equal(1L, Assert.IsType<long>(count));
    }
}