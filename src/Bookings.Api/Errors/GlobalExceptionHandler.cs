using Bookings.Application.Common.Exceptions;
using Bookings.Application.Common.Models;
using Bookings.Domain.Common;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Bookings.Api.Errors;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var problem = exception switch
        {
            ValidationException validation =>
                HandleValidation(validation),

            BookingNotFoundException notFound =>
                CreateProblem(
                    StatusCodes.Status404NotFound,
                    "Booking not found",
                    notFound.Message,
                    notFound.Code),

            DomainException domain =>
                HandleDomainException(domain),

            BadHttpRequestException badRequest =>
                CreateProblem(
                    badRequest.StatusCode,
                    "Invalid request",
                    "The HTTP request is invalid.",
                    "request.invalid"),

            _ => CreateProblem(
                StatusCodes.Status500InternalServerError,
                "Internal server error",
                "An unexpected error occurred.",
                "server.internal_error")
        };

        var correlation = httpContext.RequestServices
            .GetRequiredService<CorrelationContext>();

        problem.Instance = httpContext.Request.Path.Value;

        problem.Extensions["correlationId"] =
            correlation.CorrelationId;

        await Results.Problem(problem)
            .ExecuteAsync(httpContext);

        return true;
    }

    private static ProblemDetails HandleValidation(
        ValidationException exception)
    {
        var errors = exception.Errors
            .GroupBy(error =>
                ValidationFieldNames.Normalize(error.PropertyName))
            .ToDictionary(
                group => group.Key,
                group => group
                    .Select(error => error.ErrorMessage)
                    .Distinct()
                    .ToArray());

        var codes = exception.Errors
            .Select(error => error.ErrorCode)
            .Distinct()
            .ToArray();

        var code = codes.Length == 1
            ? codes[0]
            : "validation.failed";

        var problem = CreateProblem(
            StatusCodes.Status400BadRequest,
            "Validation failed",
            "One or more validation errors occurred.",
            code);

        problem.Extensions["errors"] = errors;

        return problem;
    }

    private static ProblemDetails HandleDomainException(
        DomainException exception)
    {
        var status = exception.Code switch
        {
            "booking.overlap" =>
                StatusCodes.Status409Conflict,

            "booking.concurrent_update" =>
                StatusCodes.Status409Conflict,

            "booking.invalid_transition" =>
                StatusCodes.Status422UnprocessableEntity,

            _ => StatusCodes.Status400BadRequest
        };

        var title = status switch
        {
            StatusCodes.Status409Conflict =>
                "Booking conflict",

            StatusCodes.Status422UnprocessableEntity =>
                "Invalid booking transition",

            _ => "Invalid booking data"
        };

        return CreateProblem(
            status,
            title,
            exception.Message,
            exception.Code);
    }

    private static ProblemDetails CreateProblem(
        int status,
        string title,
        string detail,
        string code)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail
        };

        problem.Extensions["code"] = code;

        return problem;
    }
}