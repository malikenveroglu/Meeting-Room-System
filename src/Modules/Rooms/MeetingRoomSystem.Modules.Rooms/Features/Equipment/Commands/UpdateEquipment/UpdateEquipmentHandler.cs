using MediatR;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.CreateEquipment;
using MeetingRoomSystem.Shared.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.UpdateEquipment
{
    public class UpdateEquipmentHandler : IRequestHandler<UpdateEquipmentCommand, EquipmentResponse>
    {
        private readonly IRoomsDbContext _context;

        public UpdateEquipmentHandler(IRoomsDbContext context)
        {
            _context = context;
        }

        public async Task<EquipmentResponse> Handle(UpdateEquipmentCommand request, CancellationToken cancellationToken)
        {
            var equipment = _context.Equipment.FirstOrDefault(e => e.Id == request.Id);
            if (equipment == null)
                throw new NotFoundException("Avadanlıq tapılmadı.");

            var sameName = _context.Equipment
                .IgnoreQueryFilters()
                .Where(e => e.Name == request.Name && e.Id != request.Id)
                .Select(e => new { e.IsDeleted })
                .FirstOrDefault();

            if (sameName != null)
                throw new ConflictException(sameName.IsDeleted
                    ? $"'{request.Name}' adlı avadanlıq arxivdədir. Başqa ad seçin və ya həmin avadanlığı arxivdən bərpa edin."
                    : $"'{request.Name}' adlı avadanlıq artıq mövcuddur.");

            equipment.Name = request.Name;
            equipment.DefaultRoomTypes = request.DefaultRoomTypes;
            equipment.DefaultTiers = request.DefaultTiers;
            equipment.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            return new EquipmentResponse(equipment.Id, equipment.Name, equipment.PhotoUrl, equipment.DefaultRoomTypes, equipment.DefaultTiers);
        }
    }
}
