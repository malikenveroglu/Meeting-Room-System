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
            var floors = await _context.Floors
                .IgnoreQueryFilters()
                .Where(f => f.IsDeleted)
                .OrderByDescending(f => f.UpdatedAt)
                .ToListAsync(cancellationToken);

            return floors.Select(f => new FloorResponse(f.Id, f.Name)).ToList();
        }
    }
}