using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetPublicRooms;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetPublicRoomSummary
{
    public class GetPublicRoomSummaryHandler : IRequestHandler<GetPublicRoomSummaryQuery, List<PublicRoomTypeSummary>>
    {
        private readonly IRoomsDbContext _context;

        public GetPublicRoomSummaryHandler(IRoomsDbContext context)
        {
            _context = context;
        }

        public async Task<List<PublicRoomTypeSummary>> Handle(
            GetPublicRoomSummaryQuery request, CancellationToken cancellationToken)
        {
            var rows = await _context.Rooms
                .GroupBy(r => r.Type)
                .Select(g => new
                {
                    Type = g.Key,
                    Count = g.Count(),
                    Min = g.Min(r => r.Capacity),
                    Max = g.Max(r => r.Capacity)
                })
                .ToListAsync(cancellationToken);

            return Enum.GetValues<RoomType>()
                .Select(t => rows.FirstOrDefault(x => x.Type == t) is { } row
                    ? new PublicRoomTypeSummary(t, row.Count, row.Min, row.Max)
                    : new PublicRoomTypeSummary(t, 0, 0, 0))
                .ToList();
        }
    }
}