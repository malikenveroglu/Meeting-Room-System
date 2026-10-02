using MediatR;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.CreateEquipment;
using MeetingRoomSystem.Shared.Exceptions;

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

            var nameTaken = _context.Equipment.Any(e => e.Name == request.Name && e.Id != request.Id);
            if (nameTaken)
                throw new ConflictException($"'{request.Name}' adlı avadanlıq artıq mövcuddur.");

            equipment.Name = request.Name;
            equipment.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            return new EquipmentResponse(equipment.Id, equipment.Name, equipment.PhotoUrl);
        }
    }
}
