using BookMySlot.Domain.Enums;

namespace BookMySlot.Application.DTOs.Events;

public record CreateEventRequest(
    string Title,
    string Venue,
    DateTime StartsAt,
    int TotalSeats,
    decimal Price);

public record SeatSlotDto(
    Guid Id,
    string SeatNumber,
    SlotStatus Status,
    Guid? HeldByUserId,
    DateTime? HoldExpiresAt);

public record EventSummaryDto(
    Guid Id,
    string Title,
    string Venue,
    DateTime StartsAt,
    int TotalSeats,
    int AvailableSeats,
    decimal Price);

public record EventDetailDto(
    Guid Id,
    string Title,
    string Venue,
    DateTime StartsAt,
    decimal Price,
    List<SeatSlotDto> Seats);