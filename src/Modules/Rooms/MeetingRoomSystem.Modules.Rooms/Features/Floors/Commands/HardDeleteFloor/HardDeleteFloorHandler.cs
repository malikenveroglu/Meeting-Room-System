using MediatR;
using MeetingRoomSystem.Shared.Contracts;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.HardDeleteFloor
{
    public class HardDeleteFloorHandler : IRequestHandler<HardDeleteFloorCommand, HardDeleteFloorResponse>
    {
        private readonly IRoomsDbContext _context;
        private readonly IMediator _mediator;

        public HardDeleteFloorHandler(IRoomsDbContext context, IMediator mediator)
        {
            _mediator = mediator;
            _context = context;
        }

        public async Task<HardDeleteFloorResponse> Handle(HardDeleteFloorCommand request, CancellationToken cancellationToken)
        {
            var floor = await _context.Floors
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(f => f.Id == request.Id, cancellationToken);

            if (floor == null)
                throw new NotFoundException("Mərtəbə tapılmadı.");

            if (!floor.IsDeleted)
                throw new ConflictException("Mərtəbə əvvəlcə arxivlənməlidir (adi DELETE ilə), yalnız arxivdəki mərtəbələr tam silinə bilər.");

            var hasLinkedRooms = await _context.Rooms
                .IgnoreQueryFilters()
                .AnyAsync(r => r.FloorId == floor.Id, cancellationToken);

            if (hasLinkedRooms)
                throw new ConflictException("Bu mərtəbəyə bağlı otaq(lar) var (arxivdə olsa belə) — əvvəlcə həmin otaqları tam silin (hard delete), sonra mərtəbəni sil.");

            var log = new DeletedFloorLog
            {
                OriginalFloorId = floor.Id,
                Name = floor.Name,
                DeletedAt = DateTime.UtcNow,
            };

            _context.DeletedFloorLogs.Add(log);
            _context.Floors.Remove(floor);

            await _context.SaveChangesAsync(cancellationToken);


            await _mediator.Publish(
                new AuditNotification(AuditEntityTypes.Floor, log.OriginalFloorId, log.Name, AuditActions.Deleted, new AuditChangeList().Set("Ad", log.Name).Items),
                cancellationToken);

            return new HardDeleteFloorResponse(true);
        }
    }
}