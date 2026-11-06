using MediatR;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.DeleteFloor
{
    public record DeleteFloorCommand(long Id) : IRequest<DeleteFloorResponse>;

    public record DeleteFloorResponse(bool Success);
}
