using MediatR;
using MeetingRoomSystem.Shared.Contracts;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Shared.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.DeleteEquipment
{
    public class DeleteEquipmentHandler : IRequestHandler<DeleteEquipmentCommand, DeleteEquipmentResponse>
    {
        private readonly IRoomsDbContext _context;
        private readonly IMediator _mediator;

        public DeleteEquipmentHandler(IRoomsDbContext context, IMediator mediator)
        {
            _mediator = mediator;
            _context = context;
        }

        public async Task<DeleteEquipmentResponse> Handle(DeleteEquipmentCommand request, CancellationToken cancellationToken)
        {
            var equipment = _context.Equipment.FirstOrDefault(e => e.Id == request.Id);
            if (equipment == null)
                throw new NotFoundException("Avadanlıq tapılmadı.");

            var roomNames = await _context.RoomEquipments
                .IgnoreQueryFilters()
                .Where(re => re.EquipmentId == equipment.Id)
                .Select(re => re.Room.Name)
                .Distinct()
                .OrderBy(n => n)
                .Take(6)
                .ToListAsync(cancellationToken);

            if (roomNames.Count > 0)
            {
                var shown = string.Join(", ", roomNames.Take(5)) + (roomNames.Count > 5 ? "…" : "");
                throw new ConflictException($"Bu avadanlıq otaqlarda istifadə olunur ({shown}). Arxivdəki otaqlar da daxildir. Əvvəlcə həmin otaqlardan çıxarın.");
            }

            equipment.IsDeleted = true;
            equipment.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);


            await _mediator.Publish(
                new AuditNotification(AuditEntityTypes.Equipment, equipment.Id, equipment.Name, AuditActions.Archived, Array.Empty<AuditChange>()),
                cancellationToken);

            return new DeleteEquipmentResponse(true);
        }
    }
}
