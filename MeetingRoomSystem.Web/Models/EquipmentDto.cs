namespace MeetingRoomSystem.Web.Models
{
    public record EquipmentDto(long Id, string Name, string? PhotoUrl, int DefaultRoomTypes, int DefaultTiers);
}