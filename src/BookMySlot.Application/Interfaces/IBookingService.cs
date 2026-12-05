using BookMySlot.Application.DTOs.Bookings;

namespace BookMySlot.Application.Interfaces;

public interface IBookingService
{
    Task<BookingDto> HoldSeatAsync(Guid userId, Guid seatSlotId, CancellationToken ct = default);
    Task<BookingDto> ConfirmBookingAsync(Guid userId, Guid bookingId, CancellationToken ct = default);
    Task<BookingDto> CancelBookingAsync(Guid userId, Guid bookingId, CancellationToken ct = default);
    Task<List<BookingDto>> GetMyBookingsAsync(Guid userId, CancellationToken ct = default);
}