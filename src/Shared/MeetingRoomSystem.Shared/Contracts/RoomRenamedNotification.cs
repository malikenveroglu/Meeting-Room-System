using MediatR;

namespace MeetingRoomSystem.Shared.Contracts
{
    public record RoomRenamedNotification(long RoomId, string NewName) : INotification;
}
