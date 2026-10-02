using MediatR;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.CreateEquipment
{
    public record CreateEquipmentCommand(string Name) : IRequest<EquipmentResponse>;

    public record EquipmentResponse(long Id, string Name, string? PhotoUrl = null);
}
