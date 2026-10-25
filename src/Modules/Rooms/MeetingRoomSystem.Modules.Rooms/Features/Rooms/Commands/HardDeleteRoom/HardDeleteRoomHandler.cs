using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Shared.Contracts;
using MeetingRoomSystem.Shared.Exceptions;
using Microsoft.AspNetCore.Hosting;
using MeetingRoomSystem.Modules.Rooms.Endpoints;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.HardDeleteRoom
{
    public class HardDeleteRoomHandler : IRequestHandler<HardDeleteRoomCommand, HardDeleteRoomResponse>
    {
        private readonly IRoomsDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly IMediator _mediator;

        public HardDeleteRoomHandler(IRoomsDbContext context, IWebHostEnvironment env, IMediator mediator)
        {
            _context = context;
            _env = env;
            _mediator = mediator;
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

            var photoUrls = await _context.RoomPhotos
                .IgnoreQueryFilters()
                .Where(p => p.RoomId == room.Id)
                .Select(p => p.PhotoUrl)
                .ToListAsync(cancellationToken);

            _context.DeletedRoomLogs.Add(log);
            _context.Rooms.Remove(room);

            await _context.SaveChangesAsync(cancellationToken);

            var changes = new AuditChangeList()
                .Set("Ad", log.Name)
                .Set("Mərtəbə", log.FloorName);
            await _mediator.Publish(
                new AuditNotification(AuditEntityTypes.Room, log.OriginalRoomId, log.Name, AuditActions.Deleted, changes.Items),
                cancellationToken);

            foreach (var url in photoUrls)
                PhotoStorage.DeleteIfExists(url, _env);

            return new HardDeleteRoomResponse(true);
        }
    }
}