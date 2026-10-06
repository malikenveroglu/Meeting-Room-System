using MediatR;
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

        public HardDeleteEquipmentHandler(IRoomsDbContext context, IWebHostEnvironment env)
        {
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

            return new HardDeleteEquipmentResponse(true);
        }
    }
}