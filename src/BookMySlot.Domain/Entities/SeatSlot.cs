using BookMySlot.Domain.Enums;

namespace BookMySlot.Domain.Entities;

public class SeatSlot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EventSessionId { get; set; }
    public string SeatNumber { get; set; } = string.Empty; // e.g. "A1", "A2"
    public SlotStatus Status { get; set; } = SlotStatus.Available;
    public Guid? HeldByUserId { get; set; }
    public DateTime? HoldExpiresAt { get; set; }

    // PostgreSQL optimistic concurrency token (mapped to system column xmin)
    public uint Version { get; set; }

    public EventSession EventSession { get; set; } = null!;
}