using MeetingRoomSystem.Modules.Identity.DTOs;

namespace MeetingRoomSystem.Modules.Identity.Services.Interfaces
{
    public interface IRegistrationService
    {
        Task<RegistrationPendingDto> StartAsync(RegisterDto request);

        Task<ConfirmRegistrationResultDto> ConfirmAsync(string token);

        Task<RegistrationPendingDto> ResendAsync(string email);
    }
}
