using MediatR;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetPublicRooms;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetPublicRoomById
{
    public record GetPublicRoomByIdQuery(long Id) : IRequest<PublicRoomResponse>;
}