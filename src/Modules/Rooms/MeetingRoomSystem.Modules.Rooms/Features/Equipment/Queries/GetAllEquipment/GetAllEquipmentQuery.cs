using MediatR;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.CreateEquipment;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Queries.GetAllEquipment
{
    public record GetAllEquipmentQuery(string? Search = null) : IRequest<List<EquipmentResponse>>;
}