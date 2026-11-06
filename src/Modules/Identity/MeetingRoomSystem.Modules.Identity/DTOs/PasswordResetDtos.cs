namespace MeetingRoomSystem.Modules.Identity.DTOs
{
    public record ForgotPasswordRequest(string Email);

    public record ResetPasswordRequest(string UserId, string Token, string NewPassword, string ConfirmNewPassword);
}
