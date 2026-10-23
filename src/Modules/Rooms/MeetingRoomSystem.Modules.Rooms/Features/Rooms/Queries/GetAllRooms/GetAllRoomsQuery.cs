using MediatR;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.CreateRoom;
using MeetingRoomSystem.Shared.Models;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetAllRooms
{
    public record GetAllRoomsQuery(
        string? Search = null,
        int? MinCapacity = null,
        int? MaxCapacity = null,
        long? FloorId = null,
        List<long>? EquipmentIds = null,
        RoomTier? Tier = null,
        RoomType? Type = null,
        decimal? MinPricePerHour = null,
        decimal? MaxPricePerHour = null,
        RoomSortBy SortBy = RoomSortBy.Name,
        bool Descending = false,
        int Page = 1,
        int PageSize = 10,
        RoomType? ExcludeType = null,
        decimal? MinPricePerMonth = null,
        decimal? MaxPricePerMonth = null) : IRequest<PagedResult<RoomResponse>>;
}