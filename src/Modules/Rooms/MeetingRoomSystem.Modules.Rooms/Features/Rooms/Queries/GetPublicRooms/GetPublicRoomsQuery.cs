using MediatR;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetAllRooms;
using MeetingRoomSystem.Shared.Models;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetPublicRooms
{
    public record GetPublicRoomsQuery(
        string? Search = null,
        int? MinCapacity = null,
        int? MaxCapacity = null,
        RoomTier? Tier = null,
        RoomType? Type = null,
        RoomSortBy SortBy = RoomSortBy.Name,
        bool Descending = false,
        int Page = 1,
        int PageSize = 12,
        long? FloorId = null,
        List<long>? EquipmentIds = null) : IRequest<PagedResult<PublicRoomResponse>>;
}