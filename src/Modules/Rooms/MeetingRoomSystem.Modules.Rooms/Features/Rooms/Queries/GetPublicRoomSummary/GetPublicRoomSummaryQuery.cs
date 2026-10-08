using MediatR;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetPublicRooms;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetPublicRoomSummary
{
    public record GetPublicRoomSummaryQuery : IRequest<List<PublicRoomTypeSummary>>;
}