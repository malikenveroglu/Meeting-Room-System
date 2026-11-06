using MediatR;
using MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.CreateFloor;
using MeetingRoomSystem.Shared.Models;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Queries.GetAllFloors
{
    public record GetAllFloorsQuery(
        string? Search = null,
        int Page = 1,
        int PageSize = 10) : IRequest<PagedResult<FloorResponse>>;
}