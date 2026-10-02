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
            var equipment = await _context.Equipment
                .IgnoreQueryFilters()
                .Where(e => e.IsDeleted)
                .OrderByDescending(e => e.UpdatedAt)
                .ToListAsync(cancellationToken);

            return equipment.Select(e => new EquipmentResponse(e.Id, e.Name, e.PhotoUrl)).ToList();
        }
    }
}