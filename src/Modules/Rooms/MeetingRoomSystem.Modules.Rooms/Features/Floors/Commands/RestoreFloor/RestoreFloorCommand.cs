using MediatR;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.RestoreFloor
{
    public record RestoreFloorCommand(long Id) : IRequest<RestoreFloorResponse>;

    public record RestoreFloorResponse(bool Success);
}