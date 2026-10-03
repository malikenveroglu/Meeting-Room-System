using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.CreateRoom
{
    public class CreateRoomHandler : IRequestHandler<CreateRoomCommand, RoomResponse>
    {
        private readonly IRoomsDbContext _context;

        public CreateRoomHandler(IRoomsDbContext context)
        {
            _context = context;
        }

        public async Task<RoomResponse> Handle(CreateRoomCommand request, CancellationToken cancellationToken)
        {
            var nameTaken = _context.Rooms.Any(r => r.Name == request.Name);
            if (nameTaken)
                throw new ConflictException($"'{request.Name}' adlı otaq artıq mövcuddur.");

            var floor = _context.Floors.FirstOrDefault(f => f.Id == request.FloorId);
            if (floor == null)
                throw new NotFoundException("Seçilmiş mərtəbə tapılmadı.");

            var distinctEquipmentIds = (request.EquipmentIds ?? new List<long>()).Distinct().ToList();
            var equipmentCount = _context.Equipment.Count(e => distinctEquipmentIds.Contains(e.Id));
            if (equipmentCount != distinctEquipmentIds.Count)
                throw new NotFoundException("Seçilmiş avadanlıqlardan biri və ya bir neçəsi tapılmadı.");

            var (pricePerHour, pricePerMonth) = RoomTierRates.GetRates(request.Tier);

            var room = new Room
            {
                Name = request.Name,
                Capacity = request.Capacity,
                FloorId = request.FloorId,
                Tier = request.Tier,
                PricePerHour = pricePerHour,
                PricePerMonth = pricePerMonth,
            };

            room.RoomEquipments = distinctEquipmentIds
                .Select(eqId => new RoomEquipment { EquipmentId = eqId })
                .ToList();

            _context.Rooms.Add(room);
            await _context.SaveChangesAsync(cancellationToken);

            var equipmentNames = await _context.Equipment
                .Where(e => distinctEquipmentIds.Contains(e.Id))
                .Select(e => new EquipmentItem(e.Id, e.Name))
                .ToListAsync(cancellationToken);

            return new RoomResponse(
                room.Id, room.Name, room.Capacity, floor.Id, floor.Name, equipmentNames,
                room.Tier, room.PricePerHour, room.PricePerMonth, new List<RoomPhotoResponse>());
        }
    }
}