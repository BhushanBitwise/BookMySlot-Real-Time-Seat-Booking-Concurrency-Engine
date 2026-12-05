using BookMySlot.Application.Interfaces;
using BookMySlot.Domain.Enums;
using BookMySlot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BookMySlot.Infrastructure.BackgroundJobs;

public class HoldExpiryWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<HoldExpiryWorker> _logger;

    public HoldExpiryWorker(IServiceScopeFactory scopeFactory, ILogger<HoldExpiryWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ReleaseExpiredHoldsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while releasing expired seat holds.");
            }

            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }

    private async Task ReleaseExpiredHoldsAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var notifier = scope.ServiceProvider.GetRequiredService<ISlotNotificationService>();

        var now = DateTime.UtcNow;
        var expiredSlots = await db.SeatSlots
            .Where(s => s.Status == SlotStatus.Held && s.HoldExpiresAt <= now)
            .ToListAsync(ct);

        if (expiredSlots.Count == 0) return;

        var slotIds = expiredSlots.Select(s => s.Id).ToList();
        var pendingBookings = await db.Bookings
            .Where(b => slotIds.Contains(b.SeatSlotId) && b.Status == BookingStatus.Pending)
            .ToListAsync(ct);

        foreach (var booking in pendingBookings)
            booking.Status = BookingStatus.Expired;

        foreach (var slot in expiredSlots)
        {
            slot.Status = SlotStatus.Available;
            slot.HeldByUserId = null;
            slot.HoldExpiresAt = null;
        }

        await db.SaveChangesAsync(ct);

        foreach (var slot in expiredSlots)
            await notifier.NotifySlotUpdatedAsync(slot.EventSessionId, slot.Id, SlotStatus.Available, null, null);

        _logger.LogInformation("Released {Count} expired seat holds.", expiredSlots.Count);
    }
}