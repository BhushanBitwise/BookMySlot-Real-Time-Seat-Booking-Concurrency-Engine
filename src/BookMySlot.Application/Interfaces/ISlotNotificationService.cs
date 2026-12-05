using BookMySlot.Domain.Enums;

namespace BookMySlot.Application.Interfaces;

public interface ISlotNotificationService
{
    Task NotifySlotUpdatedAsync(Guid eventSessionId, Guid seatSlotId, SlotStatus status, Guid? heldByUserId, DateTime? holdExpiresAt);
}