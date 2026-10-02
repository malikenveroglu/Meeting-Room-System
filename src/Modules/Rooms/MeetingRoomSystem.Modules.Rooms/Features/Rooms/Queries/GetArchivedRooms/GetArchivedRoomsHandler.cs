using MediatR;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.CreateRoom;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetArchivedRooms
{
    public class GetArchivedRoomsHandler : IRequestHandler<GetArchivedRoomsQuery, List<RoomResponse>>
    {
        private readonly IRoomsDbContext _context;

        public GetArchivedRoomsHandler(IRoomsDbContext context)
        {
            _context = context;
        }

        public async Task<List<RoomResponse>> Handle(GetArchivedRoomsQuery request, CancellationToken cancellationToken)
        {
            var rooms = await _context.Rooms
                .IgnoreQueryFilters()
                .Where(r => r.IsDeleted)
                .Include(r => r.Floor)
                .Include(r => r.RoomEquipments)
                    .ThenInclude(re => re.Equipment)
                .OrderByDescending(r => r.UpdatedAt)
                .ToListAsync(cancellationToken);

            return rooms.Select(r => new RoomResponse(
                    r.Id,
                    r.Name,
                    r.Capacity,
                    r.FloorId,
                    r.Floor.Name,
                    r.RoomEquipments.Select(re => new EquipmentItem(re.Equipment.Id, re.Equipment.Name)).ToList(),
                    r.Tier,
                    r.PricePerHour,
                    r.PricePerMonth,
                    r.PhotoUrl
                )).ToList();
        }
    }
}