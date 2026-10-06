using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.RestoreRoom
{
    public class RestoreRoomHandler : IRequestHandler<RestoreRoomCommand, RestoreRoomResponse>
    {
        private readonly IRoomsDbContext _context;

        public RestoreRoomHandler(IRoomsDbContext context)
        {
            _context = context;
        }

        public async Task<RestoreRoomResponse> Handle(RestoreRoomCommand request, CancellationToken cancellationToken)
        {
            var room = _context.Rooms
                .IgnoreQueryFilters()
                .FirstOrDefault(r => r.Id == request.Id);

            if (room == null)
                throw new NotFoundException("Otaq tapılmadı.");

            if (!room.IsDeleted)
                throw new ConflictException("Bu otaq artıq aktivdir.");

            var floorIsActive = await _context.Floors
                .AnyAsync(f => f.Id == room.FloorId, cancellationToken);

            if (!floorIsActive)
                throw new ConflictException("Otağın mərtəbəsi arxivdədir. Əvvəlcə mərtəbəni aktivləşdirin, sonra otağı bərpa edin.");

            room.IsDeleted = false;
            room.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            return new RestoreRoomResponse(true);
        }
    }
}