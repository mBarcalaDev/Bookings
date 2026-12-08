namespace Bookings.Infrastructure.Persistence.Outbox;

public sealed class OutboxMessage
{
    public Guid Id { get; private set; }

    public string Type { get; private set; } = null!;

    public string Payload { get; private set; } = null!;

    public DateTimeOffset OccurredAtUtc { get; private set; }

    public DateTimeOffset? ProcessedAtUtc { get; private set; }

    public DateTimeOffset NextAttemptAtUtc { get; private set; }

    public int Attempts { get; private set; }

    public string? LastError { get; private set; }

    private OutboxMessage()
    {
    }

    public OutboxMessage(
        Guid id,
        string type,
        string payload,
        DateTimeOffset occurredAtUtc)
    {
        Id = id;
        Type = type;
        Payload = payload;
        OccurredAtUtc = occurredAtUtc.ToUniversalTime();
        NextAttemptAtUtc = OccurredAtUtc;
    }

    public void MarkAsProcessed(DateTimeOffset utcNow)
    {
        ProcessedAtUtc = utcNow.ToUniversalTime();
        LastError = null;
    }

    public void RegisterFailure(
        string error,
        DateTimeOffset utcNow)
    {
        Attempts++;

        LastError = error.Length > 2000
            ? error[..2000]
            : error;

        var delayInSeconds = Math.Min(
            300,
            Math.Pow(2, Math.Min(Attempts, 9)));

        NextAttemptAtUtc = utcNow
            .ToUniversalTime()
            .AddSeconds(delayInSeconds);
    }
}