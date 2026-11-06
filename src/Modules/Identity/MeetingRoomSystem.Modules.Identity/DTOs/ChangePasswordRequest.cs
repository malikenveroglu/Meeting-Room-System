namespace MeetingRoomSystem.Modules.Identity.DTOs
{
    public record ChangePasswordRequest(string CurrentPassword, string NewPassword, string ConfirmNewPassword);
}