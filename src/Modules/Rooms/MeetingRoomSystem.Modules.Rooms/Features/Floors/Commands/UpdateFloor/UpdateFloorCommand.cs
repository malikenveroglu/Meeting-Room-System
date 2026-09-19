using MediatR;
using MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.CreateFloor;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.UpdateFloor
{
    public record UpdateFloorCommand(long Id, string Name) : IRequest<FloorResponse>;
}
