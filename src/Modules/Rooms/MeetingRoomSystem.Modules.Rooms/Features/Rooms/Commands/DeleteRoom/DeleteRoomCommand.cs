using MediatR;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.DeleteRoom
{
    public record DeleteRoomCommand(long Id) : IRequest<DeleteRoomResponse>;

    public record DeleteRoomResponse(bool Success);
}
