using MediatR;

namespace MeetingRoomSystem.Modules.Identity.Features.Users.Commands.ChangeMyPassword
{
    public record ChangeMyPasswordCommand(string UserId, string CurrentPassword, string NewPassword, string ConfirmNewPassword) : IRequest<Unit>;
}