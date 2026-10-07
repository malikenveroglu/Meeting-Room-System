using MediatR;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.CreateEquipment;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.UpdateEquipment
{
    public record UpdateEquipmentCommand(long Id, string Name, int DefaultRoomTypes = 0) : IRequest<EquipmentResponse>;
}
