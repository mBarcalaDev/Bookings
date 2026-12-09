using Bookings.Api.Errors;
using Bookings.Api.Health;
using Bookings.Api.Middleware;
using Bookings.Application;
using Bookings.Application.Common.Models;
using Bookings.Infrastructure;
using Bookings.Infrastructure.Messaging;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

// Logging

builder.Logging.AddSimpleConsole(options =>
{
    options.IncludeScopes = true;
});

// Application and Infrastructure

builder.Services.AddApplication();

builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("Bookings")
    ?? throw new InvalidOperationException(
        "Bookings connection string is missing."));

builder.Services.AddMessaging(
    builder.Configuration["RabbitMq:Host"]
    ?? throw new InvalidOperationException(
        "RabbitMQ host is missing."),
    builder.Configuration["RabbitMq:Username"]
    ?? throw new InvalidOperationException(
        "RabbitMQ username is missing."),
    builder.Configuration["RabbitMq:Password"]
    ?? throw new InvalidOperationException(
        "RabbitMQ password is missing."),
    builder.Configuration.GetValue("RabbitMq:Port", 5672));

// Controllers and model binding

builder.Services
    .AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .GroupBy(entry =>
                    ValidationFieldNames.Normalize(entry.Key))
                .ToDictionary(
                    group => group.Key,
                    group => group
                        .SelectMany(entry => entry.Value!.Errors)
                        .Select(error =>
                            string.IsNullOrWhiteSpace(error.ErrorMessage)
                                ? "Invalid value."
                                : error.ErrorMessage)
                        .Distinct()
                        .ToArray());

            var correlation = context.HttpContext.RequestServices
                .GetRequiredService<CorrelationContext>();

            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid request",
                Detail = "One or more request fields are invalid.",
                Instance = context.HttpContext.Request.Path.Value
            };

            problem.Extensions["code"] = "request.invalid";
            problem.Extensions["errors"] = errors;
            problem.Extensions["correlationId"] =
                correlation.CorrelationId;

            var response = new BadRequestObjectResult(problem);

            response.ContentTypes.Add(
                "application/problem+json");

            return response;
        };
    });

// Error handling

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        var correlation = context.HttpContext.RequestServices
            .GetRequiredService<CorrelationContext>();

        context.ProblemDetails.Extensions.TryAdd(
            "correlationId",
            correlation.CorrelationId);

        context.ProblemDetails.Extensions.TryAdd(
            "code",
            $"http.{context.ProblemDetails.Status}");

        context.ProblemDetails.Instance ??=
            context.HttpContext.Request.Path.Value;
    };
});

// Swagger

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// CORS

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy
            .WithOrigins(
                builder.Configuration["Frontend:Origin"]
                    ?? "http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders(
                "X-Correlation-Id",
                "Location");
    });
});

// Health checks

builder.Services.AddHealthChecks()
    .AddCheck<PostgresHealthCheck>("postgresql")
    .AddCheck<RabbitMqHealthCheck>("rabbitmq");

var app = builder.Build();

// Middleware

app.UseMiddleware<CorrelationIdMiddleware>();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();
app.UseCors("Frontend");

app.MapControllers();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    Predicate = registration =>
        registration.Name is "postgresql" or "rabbitmq",

    ResultStatusCodes =
    {
        [HealthStatus.Healthy] = StatusCodes.Status200OK,
        [HealthStatus.Degraded] =
            StatusCodes.Status503ServiceUnavailable,
        [HealthStatus.Unhealthy] =
            StatusCodes.Status503ServiceUnavailable
    },

    ResponseWriter = async (context, report) =>
    {
        await context.Response.WriteAsJsonAsync(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.ToDictionary(
                entry => entry.Key,
                entry => entry.Value.Status.ToString())
        });
    }
});

app.Run();

public partial class Program
{
}