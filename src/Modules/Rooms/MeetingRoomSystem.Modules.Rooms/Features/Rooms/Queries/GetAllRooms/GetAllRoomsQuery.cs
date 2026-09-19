using MediatR;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.CreateRoom;
using MeetingRoomSystem.Shared.Models;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetAllRooms
{
    // F1: otaq kataloqu — axtarış, filtrləmə, sıralama və pagination bir yerdə
    public record GetAllRoomsQuery(
        string? Search = null,          // otaq adında axtarış (contains, case-insensitive)
        int? MinCapacity = null,        // tutum >= bu ədəd
        int? MaxCapacity = null,        // tutum <= bu ədəd
        long? FloorId = null,           // yalnız bu mərtəbədəki otaqlar
        List<long>? EquipmentIds = null,// otaqda BU AVADANLIQLARIN HAMISI olmalıdır (AND)
        RoomSortBy SortBy = RoomSortBy.Name,
        bool Descending = false,
        int Page = 1,                   // 1-dən başlayır
        int PageSize = 10) : IRequest<PagedResult<RoomResponse>>;
}