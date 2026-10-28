using MeetingRoomSystem.Modules.Identity.DTOs;

namespace MeetingRoomSystem.Modules.Identity.Services.Interfaces
{
    public interface IPasswordResetService
    {
        Task RequestAsync(string email);

        Task ResetAsync(ResetPasswordRequest request);
    }
}
