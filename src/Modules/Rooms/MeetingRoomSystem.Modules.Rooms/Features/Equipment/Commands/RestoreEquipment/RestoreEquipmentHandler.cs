using MediatR;
using MeetingRoomSystem.Shared.Contracts;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Shared.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.RestoreEquipment
{
    public class RestoreEquipmentHandler : IRequestHandler<RestoreEquipmentCommand, RestoreEquipmentResponse>
    {
        private readonly IRoomsDbContext _context;
        private readonly IMediator _mediator;

        public RestoreEquipmentHandler(IRoomsDbContext context, IMediator mediator)
        {
            _mediator = mediator;
            _context = context;
        }

        public async Task<RestoreEquipmentResponse> Handle(RestoreEquipmentCommand request, CancellationToken cancellationToken)
        {
            var equipment = _context.Equipment
                .IgnoreQueryFilters()
                .FirstOrDefault(e => e.Id == request.Id);

            if (equipment == null)
                throw new NotFoundException("Avadanlıq tapılmadı.");

            if (!equipment.IsDeleted)
                throw new ConflictException("Bu avadanlıq artıq aktivdir.");

            equipment.IsDeleted = false;
            equipment.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);


            await _mediator.Publish(
                new AuditNotification(AuditEntityTypes.Equipment, equipment.Id, equipment.Name, AuditActions.Restored, Array.Empty<AuditChange>()),
                cancellationToken);

            return new RestoreEquipmentResponse(true);
        }
    }
}