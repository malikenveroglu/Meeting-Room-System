namespace MeetingRoomSystem.Modules.Identity.DTOs
{
    public record RegistrationPendingDto(string Email, DateTime ExpiresAt);

    public record ConfirmRegistrationRequest(string Token);

    public record ResendConfirmationRequest(string Email);

    public record ConfirmRegistrationResultDto(string UserName);
}
