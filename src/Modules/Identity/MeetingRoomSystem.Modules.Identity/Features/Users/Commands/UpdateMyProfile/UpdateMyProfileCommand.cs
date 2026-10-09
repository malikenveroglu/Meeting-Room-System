using MediatR;
using MeetingRoomSystem.Modules.Identity.DTOs;

namespace MeetingRoomSystem.Modules.Identity.Features.Users.Commands.UpdateMyProfile
{
    public record UpdateMyProfileCommand(string UserId, string Name, string Surname, string? Company) : IRequest<UserDto>;
}