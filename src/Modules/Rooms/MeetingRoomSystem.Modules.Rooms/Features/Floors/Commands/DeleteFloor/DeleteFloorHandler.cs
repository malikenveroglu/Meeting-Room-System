using MediatR;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.DeleteFloor
{
    public class DeleteFloorHandler : IRequestHandler<DeleteFloorCommand, DeleteFloorResponse>
    {
        private readonly IRoomsDbContext _context;

        public DeleteFloorHandler(IRoomsDbContext context)
        {
            _context = context;
        }

        public async Task<DeleteFloorResponse> Handle(DeleteFloorCommand request, CancellationToken cancellationToken)
        {
            var floor = _context.Floors.FirstOrDefault(f => f.Id == request.Id);
            if (floor == null)
                throw new NotFoundException("Mərtəbə tapılmadı.");

            var hasRooms = _context.Rooms.Any(r => r.FloorId == request.Id);
            if (hasRooms)
                throw new ConflictException("Bu mərtəbədə otaqlar var, əvvəlcə otaqları silin və ya başqa mərtəbəyə köçürün.");

            // Soft delete — F1/F8 tarixçəsi üçün fiziki silmirik
            floor.IsDeleted = true;
            floor.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            return new DeleteFloorResponse(true);
        }
    }
}
