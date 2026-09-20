using MediatR;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.CreateRoom;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetArchivedRooms
{
    public record GetArchivedRoomsQuery : IRequest<List<RoomResponse>>;
}