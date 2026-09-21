using MediatR;
using MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.CreateFloor;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Queries.GetFloorById
{
    public record GetFloorByIdQuery(long Id) : IRequest<FloorResponse>;
}