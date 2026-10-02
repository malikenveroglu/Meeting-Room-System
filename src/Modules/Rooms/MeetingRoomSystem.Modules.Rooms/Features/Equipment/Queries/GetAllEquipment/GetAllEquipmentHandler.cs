using MediatR;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.CreateEquipment;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Queries.GetAllEquipment
{
    public class GetAllEquipmentHandler : IRequestHandler<GetAllEquipmentQuery, List<EquipmentResponse>>
    {
        private readonly IRoomsDbContext _context;

        public GetAllEquipmentHandler(IRoomsDbContext context)
        {
            _context = context;
        }

        public async Task<List<EquipmentResponse>> Handle(GetAllEquipmentQuery request, CancellationToken cancellationToken)
        {
            var query = _context.Equipment.AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim();
                query = query.Where(e => EF.Functions.Like(e.Name, $"%{search}%"));
            }

            return await query
                .OrderBy(e => e.Name)
                .Select(e => new EquipmentResponse(e.Id, e.Name, e.PhotoUrl))
                .ToListAsync(cancellationToken);
        }
    }
}