using BookMySlot.API.Hubs;
using BookMySlot.Application.Interfaces;
using BookMySlot.Domain.Enums;
using Microsoft.AspNetCore.SignalR;

namespace BookMySlot.API.Services;

public class SignalRSlotNotificationService : ISlotNotificationService
{
    private readonly IHubContext<SlotHub> _hub;

    public SignalRSlotNotificationService(IHubContext<SlotHub> hub) => _hub = hub;

    public async Task NotifySlotUpdatedAsync(
        Guid eventSessionId, Guid seatSlotId, SlotStatus status, Guid? heldByUserId, DateTime? holdExpiresAt)
    {
        await _hub.Clients.Group(eventSessionId.ToString())
            .SendAsync("SlotUpdated", new
            {
                eventSessionId,
                seatSlotId,
                status,
                heldByUserId,
                holdExpiresAt
            });
    }
}