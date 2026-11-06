using MediatR;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.CreateFloor
{
    public record CreateFloorCommand(string Name) : IRequest<FloorResponse>;

    public record FloorResponse(long Id, string Name);
}
