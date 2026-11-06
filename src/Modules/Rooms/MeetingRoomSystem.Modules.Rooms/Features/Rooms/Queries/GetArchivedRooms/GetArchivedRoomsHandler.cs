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
            var query = _context.Rooms
                .IgnoreQueryFilters()
                .Where(r => r.IsDeleted)
                .Include(r => r.Floor)
                .Include(r => r.RoomEquipments)
                    .ThenInclude(re => re.Equipment)
                .Include(r => r.Photos)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim();
                query = query.Where(r => EF.Functions.Like(r.Name, $"%{search}%"));
            }

            if (request.MinCapacity is > 0)
                query = query.Where(r => r.Capacity >= request.MinCapacity);

            if (request.MaxCapacity is > 0)
                query = query.Where(r => r.Capacity <= request.MaxCapacity);

            if (request.FloorId is > 0)
                query = query.Where(r => r.FloorId == request.FloorId);

            var equipmentIds = (request.EquipmentIds ?? new List<long>()).Distinct().ToList();
            if (equipmentIds.Count > 0)
            {
                foreach (var equipmentId in equipmentIds)
                {
                    var id = equipmentId;
                    query = query.Where(r => r.RoomEquipments.Any(re => re.EquipmentId == id));
                }
            }

            if (request.Tier.HasValue)
                query = query.Where(r => r.Tier == request.Tier.Value);

            if (request.MinPricePerHour is > 0)
                query = query.Where(r => r.PricePerHour >= request.MinPricePerHour);

            if (request.MaxPricePerHour is > 0)
                query = query.Where(r => r.PricePerHour <= request.MaxPricePerHour);

            if (request.MinPricePerMonth is > 0)
                query = query.Where(r => r.PricePerMonth >= request.MinPricePerMonth);

            if (request.MaxPricePerMonth is > 0)
                query = query.Where(r => r.PricePerMonth <= request.MaxPricePerMonth);

            var rooms = await query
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
                    r.Type,
                    r.PricePerHour,
                    r.PricePerMonth,
                    r.Photos.Select(p => new RoomPhotoResponse(p.Id, p.PhotoUrl, p.IsMain)).ToList()
                )).ToList();
        }
    }
}