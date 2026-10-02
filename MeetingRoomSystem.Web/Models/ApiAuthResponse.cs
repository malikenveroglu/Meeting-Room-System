namespace MeetingRoomSystem.Web.Models
{
    public record ApiAuthResponse(string Token, string UserId, string UserName, string Role);

    public record ApiErrorResponse(string Error);
}