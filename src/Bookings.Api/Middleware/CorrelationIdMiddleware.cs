using Bookings.Application.Common.Models;

namespace Bookings.Api.Middleware;

public sealed class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-Id";

    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdMiddleware> _logger;

    public CorrelationIdMiddleware(
        RequestDelegate next,
        ILogger<CorrelationIdMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context,
        CorrelationContext correlation)
    {
        var incomingId = context.Request.Headers[HeaderName]
            .FirstOrDefault();

        correlation.CorrelationId =
            IsValid(incomingId)
                ? incomingId!
                : Guid.NewGuid().ToString("D");

        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] =
                correlation.CorrelationId;

            return Task.CompletedTask;
        });

        using var scope = _logger.BeginScope(
            new Dictionary<string, object>
            {
                ["CorrelationId"] = correlation.CorrelationId
            });

        await _next(context);
    }

    private static bool IsValid(string? value)
    {
        return !string.IsNullOrWhiteSpace(value)
               && value.Length <= 128
               && value.All(character =>
                   char.IsAsciiLetterOrDigit(character)
                   || character is '-' or '_' or '.');
    }
}