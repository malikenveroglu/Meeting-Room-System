using MediatR;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.CreateRoom;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetRoomById
{
    public record GetRoomByIdQuery(long Id) : IRequest<RoomResponse>;
}
