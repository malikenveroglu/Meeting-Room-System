namespace MeetingRoomSystem.Modules.Identity.DTOs
{
    public record UpdateProfileRequest(string Name, string Surname, string? Company);
}