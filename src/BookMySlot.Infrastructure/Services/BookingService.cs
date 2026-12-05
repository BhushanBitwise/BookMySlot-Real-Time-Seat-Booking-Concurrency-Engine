using BookMySlot.Application.DTOs.Bookings;
using BookMySlot.Application.Interfaces;
using BookMySlot.Domain.Entities;
using BookMySlot.Domain.Enums;
using BookMySlot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BookMySlot.Infrastructure.Services;

public class BookingService : IBookingService
{
    private readonly AppDbContext _db;
    private readonly ISlotNotificationService _notifier;

    public BookingService(AppDbContext db, ISlotNotificationService notifier)
    {
        _db = db;
        _notifier = notifier;
    }

    public async Task<BookingDto> HoldSeatAsync(Guid userId, Guid seatSlotId, CancellationToken ct = default)
    {
        var slot = await _db.SeatSlots
            .Include(s => s.EventSession)
            .FirstOrDefaultAsync(s => s.Id == seatSlotId, ct)
            ?? throw new KeyNotFoundException("Seat slot not found.");

        var now = DateTime.UtcNow;
        var isExpiredHold = slot.Status == SlotStatus.Held && slot.HoldExpiresAt <= now;

        if (slot.Status != SlotStatus.Available && !isExpiredHold)
            throw new InvalidOperationException($"Seat {slot.SeatNumber} is currently {slot.Status}.");

        slot.Status = SlotStatus.Held;
        slot.HeldByUserId = userId;
        slot.HoldExpiresAt = now.AddMinutes(10);

        var booking = new Booking
        {
            UserId = userId,
            SeatSlotId = slot.Id,
            Status = BookingStatus.Pending,
            Amount = slot.EventSession.Price
        };

        _db.Bookings.Add(booking);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException("Seat was just grabbed by another user. Please pick another seat.");
        }

        await _notifier.NotifySlotUpdatedAsync(slot.EventSessionId, slot.Id, slot.Status, slot.HeldByUserId, slot.HoldExpiresAt);

        return new BookingDto(
            booking.Id, slot.Id, slot.SeatNumber, slot.EventSession.Title,
            booking.Status, booking.Amount, booking.CreatedAt, booking.ConfirmedAt, slot.HoldExpiresAt);
    }

    public async Task<BookingDto> ConfirmBookingAsync(Guid userId, Guid bookingId, CancellationToken ct = default)
    {
        var booking = await _db.Bookings
            .Include(b => b.SeatSlot)
            .ThenInclude(s => s.EventSession)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.UserId == userId, ct)
            ?? throw new KeyNotFoundException("Booking not found.");

        if (booking.Status != BookingStatus.Pending)
            throw new InvalidOperationException($"Cannot confirm booking in {booking.Status} state.");

        var slot = booking.SeatSlot;
        if (slot.Status != SlotStatus.Held || slot.HeldByUserId != userId || slot.HoldExpiresAt <= DateTime.UtcNow)
            throw new InvalidOperationException("Your 10-minute seat hold has expired.");

        slot.Status = SlotStatus.Booked;
        slot.HoldExpiresAt = null;
        booking.Status = BookingStatus.Confirmed;
        booking.ConfirmedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        await _notifier.NotifySlotUpdatedAsync(slot.EventSessionId, slot.Id, slot.Status, slot.HeldByUserId, null);

        return new BookingDto(
            booking.Id, slot.Id, slot.SeatNumber, slot.EventSession.Title,
            booking.Status, booking.Amount, booking.CreatedAt, booking.ConfirmedAt, null);
    }

    public async Task<BookingDto> CancelBookingAsync(Guid userId, Guid bookingId, CancellationToken ct = default)
    {
        var booking = await _db.Bookings
            .Include(b => b.SeatSlot)
            .ThenInclude(s => s.EventSession)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.UserId == userId, ct)
            ?? throw new KeyNotFoundException("Booking not found.");

        if (booking.Status is BookingStatus.Cancelled or BookingStatus.Expired)
            throw new InvalidOperationException($"Booking is already {booking.Status}.");

        booking.Status = BookingStatus.Cancelled;

        var slot = booking.SeatSlot;
        slot.Status = SlotStatus.Available;
        slot.HeldByUserId = null;
        slot.HoldExpiresAt = null;

        await _db.SaveChangesAsync(ct);

        await _notifier.NotifySlotUpdatedAsync(slot.EventSessionId, slot.Id, slot.Status, null, null);

        return new BookingDto(
            booking.Id, slot.Id, slot.SeatNumber, slot.EventSession.Title,
            booking.Status, booking.Amount, booking.CreatedAt, booking.ConfirmedAt, null);
    }

    public async Task<List<BookingDto>> GetMyBookingsAsync(Guid userId, CancellationToken ct = default)
    {
        return await _db.Bookings
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .Select(b => new BookingDto(
                b.Id,
                b.SeatSlotId,
                b.SeatSlot.SeatNumber,
                b.SeatSlot.EventSession.Title,
                b.Status,
                b.Amount,
                b.CreatedAt,
                b.ConfirmedAt,
                b.SeatSlot.HoldExpiresAt))
            .ToListAsync(ct);
    }
}