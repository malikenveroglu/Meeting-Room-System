using MediatR;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.CreateEquipment;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Queries.GetArchivedEquipment
{
    public record GetArchivedEquipmentQuery(string? Search = null) : IRequest<List<EquipmentResponse>>;
}