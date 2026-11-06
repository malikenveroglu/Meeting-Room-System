using MediatR;

namespace MeetingRoomSystem.Shared.Contracts
{
    public record CheckRoomHasActiveBookingsQuery(long RoomId) : IRequest<bool>;
}