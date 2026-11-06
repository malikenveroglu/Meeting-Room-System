using MediatR;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRoomCancellations
{
    public record GetRoomCancellationsQuery(
        DateTime? From = null,
        DateTime? To = null,
        int Top = 10) : IRequest<List<RoomCancellationItem>>;

    public record RoomCancellationItem(long RoomId, string RoomName, int CancelledCount);
}