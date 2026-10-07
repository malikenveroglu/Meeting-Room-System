using MediatR;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.CreateEquipment
{
    public record CreateEquipmentCommand(string Name, int DefaultRoomTypes = 0, int DefaultTiers = 0) : IRequest<EquipmentResponse>;

    public record EquipmentResponse(long Id, string Name, string? PhotoUrl = null, int DefaultRoomTypes = 0, int DefaultTiers = 0);
}