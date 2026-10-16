namespace MeetingRoomSystem.Web.Models
{
    public record CoworkingQrDto(string Token, DateTime ValidFrom, DateTime ValidTo, bool IsActive);

    public record CoworkingVerifyDto(
        string State, bool Valid, string? Holder, string? Plan, DateTime? ValidFrom, DateTime? ValidTo);
}
