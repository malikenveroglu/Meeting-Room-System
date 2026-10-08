using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.CreateRoom;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetPublicRooms
{
    public record PublicRoomPhoto(string PhotoUrl, bool IsMain);

    public record PublicRoomResponse(
        long Id,
        string Name,
        int Capacity,
        string FloorName,
        RoomType Type,
        RoomTier Tier,
        List<string> Equipment,
        List<PublicRoomPhoto> Photos)
    {
        public static PublicRoomResponse From(RoomResponse room) => new(
            room.Id,
            room.Name,
            room.Capacity,
            room.FloorName,
            room.Type,
            room.Tier,
            room.Equipment.Select(e => e.Name).OrderBy(n => n).ToList(),
            (room.Photos ?? new List<RoomPhotoResponse>())
                .OrderByDescending(p => p.IsMain)
                .Select(p => new PublicRoomPhoto(p.PhotoUrl, p.IsMain))
                .ToList());
    }

    public record PublicRoomTypeSummary(RoomType Type, int RoomCount, int MinCapacity, int MaxCapacity);
}