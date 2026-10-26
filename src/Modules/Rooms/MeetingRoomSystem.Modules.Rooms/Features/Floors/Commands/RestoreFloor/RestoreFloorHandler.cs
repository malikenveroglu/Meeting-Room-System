using MediatR;
using MeetingRoomSystem.Shared.Contracts;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Shared.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.RestoreFloor
{
    public class RestoreFloorHandler : IRequestHandler<RestoreFloorCommand, RestoreFloorResponse>
    {
        private readonly IRoomsDbContext _context;
        private readonly IMediator _mediator;

        public RestoreFloorHandler(IRoomsDbContext context, IMediator mediator)
        {
            _mediator = mediator;
            _context = context;
        }

        public async Task<RestoreFloorResponse> Handle(RestoreFloorCommand request, CancellationToken cancellationToken)
        {
            var floor = _context.Floors
                .IgnoreQueryFilters()
                .FirstOrDefault(f => f.Id == request.Id);

            if (floor == null)
                throw new NotFoundException("Mərtəbə tapılmadı.");

            if (!floor.IsDeleted)
                throw new ConflictException("Bu mərtəbə artıq aktivdir.");

            floor.IsDeleted = false;
            floor.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);


            await _mediator.Publish(
                new AuditNotification(AuditEntityTypes.Floor, floor.Id, floor.Name, AuditActions.Restored, Array.Empty<AuditChange>()),
                cancellationToken);

            return new RestoreFloorResponse(true);
        }
    }
}