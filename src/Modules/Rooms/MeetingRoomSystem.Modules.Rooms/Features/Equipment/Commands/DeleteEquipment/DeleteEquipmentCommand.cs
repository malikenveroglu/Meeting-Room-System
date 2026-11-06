using MediatR;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.DeleteEquipment
{
    public record DeleteEquipmentCommand(long Id) : IRequest<DeleteEquipmentResponse>;

    public record DeleteEquipmentResponse(bool Success);
}
