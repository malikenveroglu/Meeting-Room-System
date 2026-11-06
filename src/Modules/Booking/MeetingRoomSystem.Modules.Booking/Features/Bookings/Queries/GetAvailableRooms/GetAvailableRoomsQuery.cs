using MediatR;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.CreateRoom;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetAvailableRooms
{
    public record GetAvailableRoomsQuery(
        DateTime StartTime,
        DateTime EndTime,
        int? MinCapacity,
        long? FloorId,
        List<long>? EquipmentIds,
        MeetingRoomSystem.Modules.Rooms.Entities.RoomType? RoomType = null) : IRequest<List<RoomResponse>>;
}