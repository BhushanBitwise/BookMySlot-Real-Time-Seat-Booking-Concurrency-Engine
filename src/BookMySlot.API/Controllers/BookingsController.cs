using System.Security.Claims;
using BookMySlot.Application.DTOs.Bookings;
using BookMySlot.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookMySlot.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public BookingsController(IBookingService bookingService) => _bookingService = bookingService;

    private Guid GetUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost("hold")]
    public async Task<IActionResult> HoldSeat([FromBody] HoldSeatRequest request, CancellationToken ct)
    {
        try
        {
            var result = await _bookingService.HoldSeatAsync(GetUserId(), request.SeatSlotId, ct);
            return Ok(result);
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPost("{bookingId:guid}/confirm")]
    public async Task<IActionResult> Confirm(Guid bookingId, CancellationToken ct)
    {
        try
        {
            return Ok(await _bookingService.ConfirmBookingAsync(GetUserId(), bookingId, ct));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPost("{bookingId:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid bookingId, CancellationToken ct)
    {
        try
        {
            return Ok(await _bookingService.CancelBookingAsync(GetUserId(), bookingId, ct));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpGet("my")]
    public async Task<IActionResult> MyBookings(CancellationToken ct)
        => Ok(await _bookingService.GetMyBookingsAsync(GetUserId(), ct));
}