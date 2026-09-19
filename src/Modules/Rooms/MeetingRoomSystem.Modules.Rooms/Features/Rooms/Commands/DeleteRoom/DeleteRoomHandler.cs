using MediatR;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.DeleteRoom
{
    public class DeleteRoomHandler : IRequestHandler<DeleteRoomCommand, DeleteRoomResponse>
    {
        private readonly IRoomsDbContext _context;

        public DeleteRoomHandler(IRoomsDbContext context)
        {
            _context = context;
        }

        public async Task<DeleteRoomResponse> Handle(DeleteRoomCommand request, CancellationToken cancellationToken)
        {
            var room = _context.Rooms.FirstOrDefault(r => r.Id == request.Id);
            if (room == null)
                throw new NotFoundException("Otaq tapılmadı.");

            // TODO (3-cü addım, Booking modulu bağlananda): əgər otağın aktiv/gələcək bronları varsa,
            // burda ConflictException atılmalıdır ki, bron edilmiş otaq silinməsin.

            room.IsDeleted = true;
            room.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            return new DeleteRoomResponse(true);
        }
    }
}
