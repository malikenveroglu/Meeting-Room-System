using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.CreateFloor;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Queries.GetArchivedFloors
{
    public class GetArchivedFloorsHandler : IRequestHandler<GetArchivedFloorsQuery, List<FloorResponse>>
    {
        private readonly IRoomsDbContext _context;

        public GetArchivedFloorsHandler(IRoomsDbContext context)
        {
            _context = context;
        }

        public async Task<List<FloorResponse>> Handle(GetArchivedFloorsQuery request, CancellationToken cancellationToken)
        {
            var query = _context.Floors
                .IgnoreQueryFilters()
                .Where(f => f.IsDeleted);

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim();
                query = query.Where(f => EF.Functions.Like(f.Name, $"%{search}%"));
            }

            var floors = await query
                .OrderByDescending(f => f.UpdatedAt)
                .ToListAsync(cancellationToken);

            return floors.Select(f => new FloorResponse(f.Id, f.Name)).ToList();
        }
    }
}