using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.Models
{
    public record RoomPhotoDto(long Id, string PhotoUrl, bool IsMain);

    public record RoomEquipmentItemDto(long Id, string Name);

    public record RoomDto(
        long Id,
        string Name,
        int Capacity,
        long FloorId,
        string FloorName,
        List<RoomEquipmentItemDto> Equipment,
        RoomTier Tier,
        RoomType Type,
        decimal PricePerHour,
        decimal PricePerMonth,
        List<RoomPhotoDto> Photos);
}