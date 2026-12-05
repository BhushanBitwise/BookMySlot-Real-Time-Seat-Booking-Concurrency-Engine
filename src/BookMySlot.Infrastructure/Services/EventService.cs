using BookMySlot.Application.DTOs.Events;
using BookMySlot.Application.Interfaces;
using BookMySlot.Domain.Entities;
using BookMySlot.Domain.Enums;
using BookMySlot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BookMySlot.Infrastructure.Services;

public class EventService : IEventService
{
    private readonly AppDbContext _db;

    public EventService(AppDbContext db) => _db = db;

    public async Task<EventDetailDto> CreateEventAsync(CreateEventRequest request, CancellationToken ct = default)
    {
        var ev = new EventSession
        {
            Title = request.Title.Trim(),
            Venue = request.Venue.Trim(),
            StartsAt = DateTime.SpecifyKind(request.StartsAt, DateTimeKind.Utc),
            TotalSeats = request.TotalSeats,
            Price = request.Price
        };

        for (int i = 1; i <= request.TotalSeats; i++)
        {
            ev.SeatSlots.Add(new SeatSlot
            {
                EventSessionId = ev.Id,
                SeatNumber = $"S{i:D2}",
                Status = SlotStatus.Available
            });
        }

        _db.EventSessions.Add(ev);
        await _db.SaveChangesAsync(ct);

        return new EventDetailDto(
            ev.Id,
            ev.Title,
            ev.Venue,
            ev.StartsAt,
            ev.Price,
            ev.SeatSlots.OrderBy(s => s.SeatNumber)
                .Select(s => new SeatSlotDto(s.Id, s.SeatNumber, s.Status, s.HeldByUserId, s.HoldExpiresAt))
                .ToList());
    }

    public async Task<List<EventSummaryDto>> GetAllEventsAsync(CancellationToken ct = default)
    {
        return await _db.EventSessions
            .OrderBy(e => e.StartsAt)
            .Select(e => new EventSummaryDto(
                e.Id,
                e.Title,
                e.Venue,
                e.StartsAt,
                e.TotalSeats,
                e.SeatSlots.Count(s => s.Status == SlotStatus.Available),
                e.Price))
            .ToListAsync(ct);
    }

    public async Task<EventDetailDto?> GetEventByIdAsync(Guid eventId, CancellationToken ct = default)
    {
        var ev = await _db.EventSessions
            .Include(e => e.SeatSlots)
            .FirstOrDefaultAsync(e => e.Id == eventId, ct);

        if (ev is null) return null;

        return new EventDetailDto(
            ev.Id,
            ev.Title,
            ev.Venue,
            ev.StartsAt,
            ev.Price,
            ev.SeatSlots.OrderBy(s => s.SeatNumber)
                .Select(s => new SeatSlotDto(s.Id, s.SeatNumber, s.Status, s.HeldByUserId, s.HoldExpiresAt))
                .ToList());
    }
}