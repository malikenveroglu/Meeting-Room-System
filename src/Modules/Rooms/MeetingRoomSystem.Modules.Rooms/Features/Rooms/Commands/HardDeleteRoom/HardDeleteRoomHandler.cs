using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.HardDeleteRoom
{
    public class HardDeleteRoomHandler : IRequestHandler<HardDeleteRoomCommand, HardDeleteRoomResponse>
    {
        private readonly IRoomsDbContext _context;

        public HardDeleteRoomHandler(IRoomsDbContext context)
        {
            _context = context;
        }

        public async Task<HardDeleteRoomResponse> Handle(HardDeleteRoomCommand request, CancellationToken cancellationToken)
        {
            var room = await _context.Rooms
                .IgnoreQueryFilters()
                .Include(r => r.Floor)
                .Include(r => r.RoomEquipments)
                    .ThenInclude(re => re.Equipment)
                .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);

            if (room == null)
                throw new NotFoundException("Otaq tapılmadı.");

            if (!room.IsDeleted)
                throw new ConflictException("Otaq əvvəlcə arxivlənməlidir (adi DELETE ilə), yalnız arxivdəki otaqlar tam silinə bilər.");

            var equipmentNames = room.RoomEquipments
                .Select(re => new { re.Equipment.Id, re.Equipment.Name })
                .ToList();

            var log = new DeletedRoomLog
            {
                OriginalRoomId = room.Id,
                Name = room.Name,
                Capacity = room.Capacity,
                FloorId = room.FloorId,
                FloorName = room.Floor.Name,
                EquipmentNamesJson = JsonSerializer.Serialize(equipmentNames),
                DeletedAt = DateTime.UtcNow,
            };

            _context.DeletedRoomLogs.Add(log);
            _context.Rooms.Remove(room);

            await _context.SaveChangesAsync(cancellationToken);

            return new HardDeleteRoomResponse(true);
        }
    }
}