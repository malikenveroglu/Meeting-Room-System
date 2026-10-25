using MediatR;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Shared.Contracts;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.DeleteRoom
{
    public class DeleteRoomHandler : IRequestHandler<DeleteRoomCommand, DeleteRoomResponse>
    {
        private readonly IRoomsDbContext _context;
        private readonly IMediator _mediator;

        public DeleteRoomHandler(IRoomsDbContext context, IMediator mediator)
        {
            _context = context;
            _mediator = mediator;
        }

        public async Task<DeleteRoomResponse> Handle(DeleteRoomCommand request, CancellationToken cancellationToken)
        {
            var room = _context.Rooms.FirstOrDefault(r => r.Id == request.Id);
            if (room == null)
                throw new NotFoundException("Otaq tapılmadı.");

            var hasActiveBookings = await _mediator.Send(new CheckRoomHasActiveBookingsQuery(room.Id), cancellationToken);
            if (hasActiveBookings)
                throw new ConflictException("Bu otağın aktiv və ya gələcək bronları var. Arxivləşdirmədən əvvəl həmin bronları ləğv edin.");

            room.IsDeleted = true;
            room.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            await _mediator.Publish(
                new AuditNotification(AuditEntityTypes.Room, room.Id, room.Name, AuditActions.Archived, Array.Empty<AuditChange>()),
                cancellationToken);

            return new DeleteRoomResponse(true);
        }
    }
}