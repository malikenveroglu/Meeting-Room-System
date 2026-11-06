namespace MeetingRoomSystem.Web.Models
{
    public record ApiAuthResponse(string Token, string UserId, string UserName, string Role, string? AvatarUrl = null);

    public record ApiErrorResponse(string Error);
}