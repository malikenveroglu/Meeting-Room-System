using MediatR;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRoomsPerformance
{
    public record GetRoomsPerformanceQuery(
        DateTime? From = null,
        DateTime? To = null,
        int Top = 10) : IRequest<List<RoomPerformanceItem>>;

    public record RoomPerformanceItem(long RoomId, string RoomName, int BookingCount, decimal TotalRevenue);
}