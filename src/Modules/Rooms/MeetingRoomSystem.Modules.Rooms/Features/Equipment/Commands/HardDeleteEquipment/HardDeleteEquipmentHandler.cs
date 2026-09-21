using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.HardDeleteEquipment
{
    public class HardDeleteEquipmentHandler : IRequestHandler<HardDeleteEquipmentCommand, HardDeleteEquipmentResponse>
    {
        private readonly IRoomsDbContext _context;

        public HardDeleteEquipmentHandler(IRoomsDbContext context)
        {
            _context = context;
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

            var log = new DeletedEquipmentLog
            {
                OriginalEquipmentId = equipment.Id,
                Name = equipment.Name,
                DeletedAt = DateTime.UtcNow,
            };

            _context.DeletedEquipmentLogs.Add(log);

            _context.Equipment.Remove(equipment);

            await _context.SaveChangesAsync(cancellationToken);

            return new HardDeleteEquipmentResponse(true);
        }
    }
}