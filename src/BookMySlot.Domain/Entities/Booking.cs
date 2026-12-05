using BookMySlot.Domain.Enums;

namespace BookMySlot.Domain.Entities;

public class Booking
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public Guid SeatSlotId { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Pending;
    public decimal Amount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ConfirmedAt { get; set; }

    public User User { get; set; } = null!;
    public SeatSlot SeatSlot { get; set; } = null!;
}