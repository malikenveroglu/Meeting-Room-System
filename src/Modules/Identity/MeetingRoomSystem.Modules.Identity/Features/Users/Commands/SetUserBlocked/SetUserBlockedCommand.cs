using MediatR;
using MeetingRoomSystem.Modules.Identity.DTOs;

namespace MeetingRoomSystem.Modules.Identity.Features.Users.Commands.SetUserBlocked
{
    public record SetUserBlockedCommand(string UserId, bool Block, string? RequestedByUserId) : IRequest<UserDto>;
}