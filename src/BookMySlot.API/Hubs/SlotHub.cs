using Microsoft.AspNetCore.SignalR;

namespace BookMySlot.API.Hubs;

public class SlotHub : Hub
{
    public async Task JoinEventRoom(string eventSessionId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, eventSessionId);
    }
}