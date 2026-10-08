using MediatR;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRoomAvailability
{
    public record BusySlot(DateTime Start, DateTime End);

    public record RoomAvailabilityResponse(long RoomId, DateTime From, DateTime To, List<BusySlot> BusySlots);

    public record GetRoomAvailabilityQuery(long RoomId, DateTime From, DateTime To)
        : IRequest<RoomAvailabilityResponse>;
}