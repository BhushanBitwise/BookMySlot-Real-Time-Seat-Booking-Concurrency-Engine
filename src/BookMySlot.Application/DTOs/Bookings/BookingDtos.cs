using BookMySlot.Domain.Enums;

namespace BookMySlot.Application.DTOs.Bookings;

public record HoldSeatRequest(Guid SeatSlotId);

public record BookingDto(
    Guid Id,
    Guid SeatSlotId,
    string SeatNumber,
    string EventTitle,
    BookingStatus Status,
    decimal Amount,
    DateTime CreatedAt,
    DateTime? ConfirmedAt,
    DateTime? HoldExpiresAt);