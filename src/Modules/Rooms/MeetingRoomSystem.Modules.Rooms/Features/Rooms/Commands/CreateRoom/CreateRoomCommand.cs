using MediatR;
using MeetingRoomSystem.Modules.Rooms.Entities;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.CreateRoom
{
    public record CreateRoomCommand(
        string Name,
        int Capacity,
        long FloorId,
        List<long> EquipmentIds,
        RoomTier Tier) : IRequest<RoomResponse>;

    public record RoomResponse(
        long Id,
        string Name,
        int Capacity,
        long FloorId,
        string FloorName,
        List<EquipmentItem> Equipment,
        RoomTier Tier,
        decimal PricePerHour,
        decimal PricePerMonth,
        string? PhotoUrl = null);

    public record EquipmentItem(long Id, string Name);
}