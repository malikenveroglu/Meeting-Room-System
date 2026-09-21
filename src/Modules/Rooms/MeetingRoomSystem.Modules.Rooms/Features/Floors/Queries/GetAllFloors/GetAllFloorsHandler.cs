using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.CreateFloor;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Queries.GetAllFloors
{
    public class GetAllFloorsHandler : IRequestHandler<GetAllFloorsQuery, List<FloorResponse>>
    {
        private readonly IRoomsDbContext _context;

        public GetAllFloorsHandler(IRoomsDbContext context)
        {
            _context = context;
        }

        public async Task<List<FloorResponse>> Handle(GetAllFloorsQuery request, CancellationToken cancellationToken)
        {
            var query = _context.Floors.AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim();
                query = query.Where(f => EF.Functions.Like(f.Name, $"%{search}%"));
            }

            return await query
                .OrderBy(f => f.Name)
                .Select(f => new FloorResponse(f.Id, f.Name))
                .ToListAsync(cancellationToken);
        }
    }
}