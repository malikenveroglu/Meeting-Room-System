using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.Models
{
    public record PublicRoomPhotoDto(string PhotoUrl, bool IsMain);

    public record PublicRoomDto(
        long Id,
        string Name,
        int Capacity,
        string FloorName,
        RoomType Type,
        RoomTier Tier,
        List<string> Equipment,
        List<PublicRoomPhotoDto> Photos);

    public record PublicFloorDto(long Id, string Name);

    public record BusySlotDto(DateTime Start, DateTime End);

    public record RoomAvailabilityDto(long RoomId, DateTime From, DateTime To, List<BusySlotDto> BusySlots);

    public record PublicApiErrorDto(string? Error);
}
