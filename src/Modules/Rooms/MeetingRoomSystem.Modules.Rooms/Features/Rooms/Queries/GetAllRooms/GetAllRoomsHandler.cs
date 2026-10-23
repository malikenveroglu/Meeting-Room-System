using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.CreateRoom;
using MeetingRoomSystem.Shared.Models;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetAllRooms
{
    public class GetAllRoomsHandler : IRequestHandler<GetAllRoomsQuery, PagedResult<RoomResponse>>
    {
        private readonly IRoomsDbContext _context;

        public GetAllRoomsHandler(IRoomsDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<RoomResponse>> Handle(GetAllRoomsQuery request, CancellationToken cancellationToken)
        {
            var query = _context.Rooms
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

            var equipmentIds = (request.EquipmentIds ?? new List<long>())
                .Distinct()
                .ToList();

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

            if (request.Type.HasValue)
                query = query.Where(r => r.Type == request.Type.Value);

            if (request.ExcludeType.HasValue)
                query = query.Where(r => r.Type != request.ExcludeType.Value);

            if (request.MinPricePerHour is > 0)
                query = query.Where(r => r.PricePerHour >= request.MinPricePerHour);

            if (request.MaxPricePerHour is > 0)
                query = query.Where(r => r.PricePerHour <= request.MaxPricePerHour);

            if (request.MinPricePerMonth is > 0)
                query = query.Where(r => r.PricePerMonth >= request.MinPricePerMonth);

            if (request.MaxPricePerMonth is > 0)
                query = query.Where(r => r.PricePerMonth <= request.MaxPricePerMonth);

            var ordered = request.SortBy switch
            {
                RoomSortBy.Capacity => request.Descending
                    ? query.OrderByDescending(r => r.Capacity)
                    : query.OrderBy(r => r.Capacity),
                RoomSortBy.FloorName => request.Descending
                    ? query.OrderByDescending(r => r.Floor.Name)
                    : query.OrderBy(r => r.Floor.Name),
                _ => request.Descending
                    ? query.OrderByDescending(r => r.Name)
                    : query.OrderBy(r => r.Name),
            };

            query = ordered.ThenBy(r => r.Id);

            var page = request.Page < 1 ? 1 : request.Page;
            var pageSize = request.PageSize < 1 ? 10 : Math.Min(request.PageSize, 1000);

            var totalCount = await query.CountAsync(cancellationToken);

            var rooms = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            var items = rooms.Select(r => new RoomResponse(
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

            return new PagedResult<RoomResponse>(items, page, pageSize, totalCount);
        }
    }
}