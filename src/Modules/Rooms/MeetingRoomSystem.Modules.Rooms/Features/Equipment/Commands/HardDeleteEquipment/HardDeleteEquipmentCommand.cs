using MediatR;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.HardDeleteEquipment
{
    public record HardDeleteEquipmentCommand(long Id) : IRequest<HardDeleteEquipmentResponse>;

    public record HardDeleteEquipmentResponse(bool Success);
}