using MediatR;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.CreateRoom;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.UpdateRoom
{
    public record UpdateRoomCommand(
        long Id,
        string Name,
        int Capacity,
        long FloorId,
        List<long> EquipmentIds,
        RoomTier Tier) : IRequest<RoomResponse>;
}