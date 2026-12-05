using BookMySlot.Application.DTOs.Events;

namespace BookMySlot.Application.Interfaces;

public interface IEventService
{
    Task<EventDetailDto> CreateEventAsync(CreateEventRequest request, CancellationToken ct = default);
    Task<List<EventSummaryDto>> GetAllEventsAsync(CancellationToken ct = default);
    Task<EventDetailDto?> GetEventByIdAsync(Guid eventId, CancellationToken ct = default);
}