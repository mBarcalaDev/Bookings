using Bookings.Api.Contracts;
using Bookings.Application.Bookings.Commands.CancelBooking;
using Bookings.Application.Bookings.Commands.ConfirmBooking;
using Bookings.Application.Bookings.Commands.CreateBooking;
using Bookings.Application.Bookings.DTOs;
using Bookings.Application.Bookings.Queries;
using Bookings.Application.Bookings.Queries.GetBookingById;
using Bookings.Application.Bookings.Queries.GetBookings;
using Bookings.Application.Common.Models;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Bookings.Api.Controllers;

[ApiController]
[Route("api/bookings")]
public sealed class BookingsController : ControllerBase
{
    private readonly ISender _sender;

    public BookingsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(
        [FromBody] CreateBookingRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateBookingCommand(
            request.ResourceId ?? string.Empty,
            request.Customer?.Name ?? string.Empty,
            request.Customer?.Email ?? string.Empty,
            request.Start ?? default,
            request.End ?? default);

        var id = await _sender.Send(
            command,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id },
            new { id });
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<BookingDto>>> GetAll(
        [FromQuery] string? resourceId = null,
        [FromQuery] DateTimeOffset? from = null,
        [FromQuery] DateTimeOffset? to = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] BookingSort sort = BookingSort.StartAscending,
        CancellationToken cancellationToken = default)
    {
        var query = new GetBookingsQuery(
            resourceId,
            from,
            to,
            page,
            pageSize,
            sort);

        var result = await _sender.Send(
            query,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookingDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new GetBookingByIdQuery(id),
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("{id:guid}/confirm")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Confirm(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _sender.Send(
            new ConfirmBookingCommand(id),
            cancellationToken);

        return Ok();
    }

    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Cancel(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)]
        CancelBookingRequest? request,
        CancellationToken cancellationToken)
    {
        await _sender.Send(
            new CancelBookingCommand(id, request?.Reason),
            cancellationToken);

        return Ok();
    }
}