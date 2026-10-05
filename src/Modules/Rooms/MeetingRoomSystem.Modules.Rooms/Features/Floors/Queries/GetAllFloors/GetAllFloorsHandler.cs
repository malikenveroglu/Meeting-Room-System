using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.CreateFloor;
using MeetingRoomSystem.Shared.Models;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Queries.GetAllFloors
{
    public class GetAllFloorsHandler : IRequestHandler<GetAllFloorsQuery, PagedResult<FloorResponse>>
    {
        private readonly IRoomsDbContext _context;

        public GetAllFloorsHandler(IRoomsDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<FloorResponse>> Handle(GetAllFloorsQuery request, CancellationToken cancellationToken)
        {
            var query = _context.Floors.AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim();
                query = query.Where(f => EF.Functions.Like(f.Name, $"%{search}%"));
            }

            var page = request.Page < 1 ? 1 : request.Page;

            var pageSize = request.PageSize < 1 ? 10 : Math.Min(request.PageSize, 1000);

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderBy(f => f.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(f => new FloorResponse(f.Id, f.Name))
                .ToListAsync(cancellationToken);

            return new PagedResult<FloorResponse>(items, page, pageSize, totalCount);
        }
    }
}