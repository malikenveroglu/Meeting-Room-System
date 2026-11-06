using MediatR;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.CreateEquipment;
using MeetingRoomSystem.Shared.Models;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Queries.GetAllEquipment
{
    public record GetAllEquipmentQuery(
        string? Search = null,
        int Page = 1,
        int PageSize = 10) : IRequest<PagedResult<EquipmentResponse>>;
}