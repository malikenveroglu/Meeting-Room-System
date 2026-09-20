using MediatR;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.HardDeleteRoom
{
    public record HardDeleteRoomCommand(long Id) : IRequest<HardDeleteRoomResponse>;

    public record HardDeleteRoomResponse(bool Success);
}