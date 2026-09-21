using MediatR;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.CreateRoom
{
    public record CreateRoomCommand(
        string Name,
        int Capacity,
        long FloorId,
        List<long> EquipmentIds) : IRequest<RoomResponse>;

    public record RoomResponse(
        long Id,
        string Name,
        int Capacity,
        long FloorId,
        string FloorName,
        List<EquipmentItem> Equipment);

    public record EquipmentItem(long Id, string Name);
}
