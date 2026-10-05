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

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderBy(f => f.Name)
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .Select(f => new FloorResponse(f.Id, f.Name))
                .ToListAsync(cancellationToken);

            return new PagedResult<FloorResponse>(items, request.Page, request.PageSize, totalCount);
        }
    }
}