using MediatR;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.DeleteEquipment
{
    public class DeleteEquipmentHandler : IRequestHandler<DeleteEquipmentCommand, DeleteEquipmentResponse>
    {
        private readonly IRoomsDbContext _context;

        public DeleteEquipmentHandler(IRoomsDbContext context)
        {
            _context = context;
        }

        public async Task<DeleteEquipmentResponse> Handle(DeleteEquipmentCommand request, CancellationToken cancellationToken)
        {
            var equipment = _context.Equipment.FirstOrDefault(e => e.Id == request.Id);
            if (equipment == null)
                throw new NotFoundException("Avadanlıq tapılmadı.");

            equipment.IsDeleted = true;
            equipment.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            return new DeleteEquipmentResponse(true);
        }
    }
}
