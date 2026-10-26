using MediatR;
using MeetingRoomSystem.Shared.Contracts;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Shared.Exceptions;
using Microsoft.AspNetCore.Hosting;
using MeetingRoomSystem.Modules.Rooms.Endpoints;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.HardDeleteEquipment
{
    public class HardDeleteEquipmentHandler : IRequestHandler<HardDeleteEquipmentCommand, HardDeleteEquipmentResponse>
    {
        private readonly IRoomsDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly IMediator _mediator;

        public HardDeleteEquipmentHandler(IRoomsDbContext context, IWebHostEnvironment env, IMediator mediator)
        {
            _mediator = mediator;
            _context = context;
            _env = env;
        }

        public async Task<HardDeleteEquipmentResponse> Handle(HardDeleteEquipmentCommand request, CancellationToken cancellationToken)
        {
            var equipment = await _context.Equipment
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(e => e.Id == request.Id, cancellationToken);

            if (equipment == null)
                throw new NotFoundException("Avadanlıq tapılmadı.");

            if (!equipment.IsDeleted)
                throw new ConflictException("Avadanlıq əvvəlcə arxivlənməlidir (adi DELETE ilə), yalnız arxivdəki avadanlıqlar tam silinə bilər.");

            var linkedRooms = await _context.RoomEquipments
                .IgnoreQueryFilters()
                .Where(re => re.EquipmentId == equipment.Id)
                .Select(re => re.Room.Name)
                .Distinct()
                .Take(6)
                .ToListAsync(cancellationToken);

            if (linkedRooms.Count > 0)
            {
                var shown = string.Join(", ", linkedRooms.Take(5)) + (linkedRooms.Count > 5 ? "…" : "");
                throw new ConflictException($"Bu avadanlıq hələ də otaqlarla əlaqəlidir ({shown}). Tam silmədən əvvəl həmin otaqlardan çıxarın.");
            }

            var log = new DeletedEquipmentLog
            {
                OriginalEquipmentId = equipment.Id,
                Name = equipment.Name,
                DeletedAt = DateTime.UtcNow,
            };

            _context.DeletedEquipmentLogs.Add(log);

            var photoUrl = equipment.PhotoUrl;

            _context.Equipment.Remove(equipment);

            await _context.SaveChangesAsync(cancellationToken);

            PhotoStorage.DeleteIfExists(photoUrl, _env);

            await _mediator.Publish(
                new AuditNotification(AuditEntityTypes.Equipment, log.OriginalEquipmentId, log.Name, AuditActions.Deleted, new AuditChangeList().Set("Ad", log.Name).Items),
                cancellationToken);

            return new HardDeleteEquipmentResponse(true);
        }
    }
}