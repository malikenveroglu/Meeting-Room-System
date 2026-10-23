using MediatR;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.CreateRoom;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetArchivedRooms
{
    public record GetArchivedRoomsQuery(
        string? Search = null,
        int? MinCapacity = null,
        int? MaxCapacity = null,
        long? FloorId = null,
        List<long>? EquipmentIds = null,
        RoomTier? Tier = null,
        decimal? MinPricePerHour = null,
        decimal? MaxPricePerHour = null,
        decimal? MinPricePerMonth = null,
        decimal? MaxPricePerMonth = null) : IRequest<List<RoomResponse>>;
}