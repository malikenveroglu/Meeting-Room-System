using MediatR;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.HardDeleteFloor
{
    public record HardDeleteFloorCommand(long Id) : IRequest<HardDeleteFloorResponse>;

    public record HardDeleteFloorResponse(bool Success);
}