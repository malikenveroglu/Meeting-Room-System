using MediatR;
using MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.CreateFloor;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Queries.GetArchivedFloors
{
    public record GetArchivedFloorsQuery(string? Search = null) : IRequest<List<FloorResponse>>;
}