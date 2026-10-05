using MediatR;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.RestoreEquipment
{
    public record RestoreEquipmentCommand(long Id) : IRequest<RestoreEquipmentResponse>;

    public record RestoreEquipmentResponse(bool Success);
}