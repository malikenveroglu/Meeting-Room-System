using MediatR;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.RestoreRoom
{
    public record RestoreRoomCommand(long Id) : IRequest<RestoreRoomResponse>;

    public record RestoreRoomResponse(bool Success);
}