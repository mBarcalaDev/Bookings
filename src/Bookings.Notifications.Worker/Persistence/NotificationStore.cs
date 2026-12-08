using Npgsql;
using NpgsqlTypes;

namespace Bookings.Notifications.Worker.Persistence;

public sealed class NotificationStore
{
    private readonly NpgsqlDataSource _dataSource;

    public NotificationStore(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task InitializeAsync(
        CancellationToken cancellationToken = default)
    {
        await using var command = _dataSource.CreateCommand("""
            CREATE SCHEMA IF NOT EXISTS notifications;

            CREATE TABLE IF NOT EXISTS notifications.records (
                event_id uuid PRIMARY KEY,
                event_type text NOT NULL,
                booking_id uuid NOT NULL,
                customer_email text NOT NULL,
                correlation_id text NOT NULL,
                occurred_at_utc timestamptz NOT NULL,
                received_at_utc timestamptz NOT NULL DEFAULT now(),
                reason text
            );
            """);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> RecordAsync(
        Guid eventId,
        string eventType,
        Guid bookingId,
        string customerEmail,
        string correlationId,
        DateTimeOffset occurredAtUtc,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        await using var command = _dataSource.CreateCommand("""
            INSERT INTO notifications.records (
                event_id,
                event_type,
                booking_id,
                customer_email,
                correlation_id,
                occurred_at_utc,
                reason
            )
            VALUES (
                @eventId,
                @eventType,
                @bookingId,
                @customerEmail,
                @correlationId,
                @occurredAtUtc,
                @reason
            )
            ON CONFLICT (event_id) DO NOTHING;
            """);

        command.Parameters.AddWithValue("eventId", eventId);
        command.Parameters.AddWithValue("eventType", eventType);
        command.Parameters.AddWithValue("bookingId", bookingId);
        command.Parameters.AddWithValue("customerEmail", customerEmail);
        command.Parameters.AddWithValue("correlationId", correlationId);

        command.Parameters.AddWithValue(
            "occurredAtUtc",
            occurredAtUtc.ToUniversalTime());

        command.Parameters.AddWithValue(
            "reason",
            NpgsqlDbType.Text,
            (object?)reason ?? DBNull.Value);

        var affectedRows = await command.ExecuteNonQueryAsync(
            cancellationToken);

        return affectedRows == 1;
    }
}