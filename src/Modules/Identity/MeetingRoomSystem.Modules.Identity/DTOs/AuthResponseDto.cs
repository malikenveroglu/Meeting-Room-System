namespace MeetingRoomSystem.Modules.Identity.DTOs
{
    public record AuthResponseDto(string Token, string UserId, string UserName, string Role, string? AvatarUrl = null);
}
