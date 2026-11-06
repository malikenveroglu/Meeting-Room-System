using MediatR;
using Microsoft.AspNetCore.Http;

namespace MeetingRoomSystem.Modules.Identity.Features.Users.Commands.UpdateMyAvatar
{
    public record UpdateMyAvatarCommand(string UserId, IFormFile? Photo) : IRequest<string?>;
}
