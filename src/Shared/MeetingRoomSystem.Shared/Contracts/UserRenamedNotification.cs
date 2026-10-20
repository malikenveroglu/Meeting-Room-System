using MediatR;

namespace MeetingRoomSystem.Shared.Contracts
{
    public record UserRenamedNotification(string UserId, string OldFullName, string NewFullName) : INotification;
}
