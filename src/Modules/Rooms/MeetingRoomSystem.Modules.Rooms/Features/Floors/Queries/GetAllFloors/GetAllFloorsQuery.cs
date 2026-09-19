using MediatR;
using MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.CreateFloor;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Queries.GetAllFloors
{
    public record GetAllFloorsQuery(string? Search = null) : IRequest<List<FloorResponse>>;
}