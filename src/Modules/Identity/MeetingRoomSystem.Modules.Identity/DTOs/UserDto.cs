namespace MeetingRoomSystem.Modules.Identity.DTOs
{
    public record UserDto(string Id, string Name, string Surname, string Email, string Role, bool IsBlocked = false, string? Company = null, string? AvatarUrl = null);
}