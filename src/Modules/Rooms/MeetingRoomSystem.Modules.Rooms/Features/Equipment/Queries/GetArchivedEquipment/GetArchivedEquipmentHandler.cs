using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.CreateEquipment;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Queries.GetArchivedEquipment
{
    public class GetArchivedEquipmentHandler : IRequestHandler<GetArchivedEquipmentQuery, List<EquipmentResponse>>
    {
        private readonly IRoomsDbContext _context;

        public GetArchivedEquipmentHandler(IRoomsDbContext context)
        {
            _context = context;
        }

        public async Task<List<EquipmentResponse>> Handle(GetArchivedEquipmentQuery request, CancellationToken cancellationToken)
        {
            var query = _context.Equipment
                .IgnoreQueryFilters()
                .Where(e => e.IsDeleted);

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim();
                query = query.Where(e => EF.Functions.Like(e.Name, $"%{search}%"));
            }

            var equipment = await query
                .OrderByDescending(e => e.UpdatedAt)
                .ToListAsync(cancellationToken);

            return equipment.Select(e => new EquipmentResponse(e.Id, e.Name, e.PhotoUrl, e.DefaultRoomTypes, e.DefaultTiers)).ToList();
        }
    }
}