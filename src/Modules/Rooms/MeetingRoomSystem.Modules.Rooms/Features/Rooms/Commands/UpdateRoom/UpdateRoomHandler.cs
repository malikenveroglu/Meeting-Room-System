using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.CreateRoom;
using MeetingRoomSystem.Shared.Contracts;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.UpdateRoom
{
    public class UpdateRoomHandler : IRequestHandler<UpdateRoomCommand, RoomResponse>
    {
        private readonly IRoomsDbContext _context;
        private readonly IMediator _mediator;

        public UpdateRoomHandler(IRoomsDbContext context, IMediator mediator)
        {
            _context = context;
            _mediator = mediator;
        }

        public async Task<RoomResponse> Handle(UpdateRoomCommand request, CancellationToken cancellationToken)
        {
            var room = _context.Rooms
                .Include(r => r.RoomEquipments)
                .Include(r => r.Photos)
                .FirstOrDefault(r => r.Id == request.Id);

            if (room == null)
                throw new NotFoundException("Otaq tapılmadı.");

            var sameName = _context.Rooms
                .IgnoreQueryFilters()
                .Where(r => r.Name == request.Name && r.Id != request.Id)
                .Select(r => new { r.IsDeleted })
                .FirstOrDefault();

            if (sameName != null)
                throw new ConflictException(sameName.IsDeleted
                    ? $"'{request.Name}' adlı otaq arxivdədir. Başqa ad seçin və ya həmin otağı arxivdən bərpa edin."
                    : $"'{request.Name}' adlı otaq artıq mövcuddur.");

            var floor = _context.Floors.FirstOrDefault(f => f.Id == request.FloorId);
            if (floor == null)
                throw new NotFoundException("Seçilmiş mərtəbə tapılmadı.");

            var distinctEquipmentIds = (request.EquipmentIds ?? new List<long>()).Distinct().ToList();
            var equipmentCount = _context.Equipment.Count(e => distinctEquipmentIds.Contains(e.Id));
            if (equipmentCount != distinctEquipmentIds.Count)
                throw new NotFoundException("Seçilmiş avadanlıqlardan biri və ya bir neçəsi tapılmadı.");

            var oldName = room.Name;
            var oldCapacity = room.Capacity;
            var oldFloorId = room.FloorId;
            var oldEquipmentIds = room.RoomEquipments.Select(re => re.EquipmentId).ToList();
            room.Name = request.Name;
            room.Capacity = request.Capacity;
            room.FloorId = request.FloorId;
            room.UpdatedAt = DateTime.UtcNow;

            room.RoomEquipments.Clear();
            foreach (var eqId in distinctEquipmentIds)
            {
                room.RoomEquipments.Add(new RoomEquipment { RoomId = room.Id, EquipmentId = eqId });
            }

            await _context.SaveChangesAsync(cancellationToken);

            if (!string.Equals(oldName, room.Name, StringComparison.Ordinal))
                await _mediator.Publish(new RoomRenamedNotification(room.Id, room.Name), cancellationToken);

            var allIds = distinctEquipmentIds.Union(oldEquipmentIds).ToList();
            var knownEquipment = await _context.Equipment
                .Where(e => allIds.Contains(e.Id))
                .Select(e => new EquipmentItem(e.Id, e.Name))
                .ToListAsync(cancellationToken);
            var equipmentNames = knownEquipment.Where(e => distinctEquipmentIds.Contains(e.Id)).ToList();

            var changes = new AuditChangeList()
                .Diff("Ad", oldName, room.Name)
                .Diff("Tutum", oldCapacity, room.Capacity);
            if (oldFloorId != room.FloorId)
            {
                var oldFloorName = _context.Floors.FirstOrDefault(f => f.Id == oldFloorId)?.Name ?? $"#{oldFloorId}";
                changes.Diff("Mərtəbə", oldFloorName, floor.Name);
            }
            changes.Diff("Avadanlıq",
                string.Join(", ", knownEquipment.Where(e => oldEquipmentIds.Contains(e.Id)).Select(e => e.Name).OrderBy(n => n)),
                string.Join(", ", equipmentNames.Select(e => e.Name).OrderBy(n => n)));
            if (changes.Count > 0)
                await _mediator.Publish(
                    new AuditNotification(AuditEntityTypes.Room, room.Id, room.Name, AuditActions.Updated, changes.Items),
                    cancellationToken);

            var photos = room.Photos
                .Select(p => new RoomPhotoResponse(p.Id, p.PhotoUrl, p.IsMain))
                .ToList();

            return new RoomResponse(
                room.Id, room.Name, room.Capacity, floor.Id, floor.Name, equipmentNames,
                room.Tier, room.Type, room.PricePerHour, room.PricePerMonth, photos);
        }
    }
}