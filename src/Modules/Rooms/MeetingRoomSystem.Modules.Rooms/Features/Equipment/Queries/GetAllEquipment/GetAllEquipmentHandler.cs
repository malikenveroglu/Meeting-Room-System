using MediatR;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.CreateEquipment;
using MeetingRoomSystem.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Queries.GetAllEquipment
{
    public class GetAllEquipmentHandler : IRequestHandler<GetAllEquipmentQuery, PagedResult<EquipmentResponse>>
    {
        private readonly IRoomsDbContext _context;

        public GetAllEquipmentHandler(IRoomsDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<EquipmentResponse>> Handle(GetAllEquipmentQuery request, CancellationToken cancellationToken)
        {
            var query = _context.Equipment.AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim();
                query = query.Where(e => EF.Functions.Like(e.Name, $"%{search}%"));
            }

            var page = request.Page < 1 ? 1 : request.Page;

            var pageSize = request.PageSize < 1 ? 10 : Math.Min(request.PageSize, 1000);

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderBy(e => e.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(e => new EquipmentResponse(e.Id, e.Name, e.PhotoUrl, e.DefaultRoomTypes, e.DefaultTiers))
                .ToListAsync(cancellationToken);

            return new PagedResult<EquipmentResponse>(items, page, pageSize, totalCount);
        }
    }
}