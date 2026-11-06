using MediatR;
using MeetingRoomSystem.Shared.Contracts;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.CreateFloor;
using MeetingRoomSystem.Shared.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.UpdateFloor
{
    public class UpdateFloorHandler : IRequestHandler<UpdateFloorCommand, FloorResponse>
    {
        private readonly IRoomsDbContext _context;
        private readonly IMediator _mediator;

        public UpdateFloorHandler(IRoomsDbContext context, IMediator mediator)
        {
            _mediator = mediator;
            _context = context;
        }

        public async Task<FloorResponse> Handle(UpdateFloorCommand request, CancellationToken cancellationToken)
        {
            var floor = _context.Floors.FirstOrDefault(f => f.Id == request.Id);
            if (floor == null)
                throw new NotFoundException("Mərtəbə tapılmadı.");

            var sameName = _context.Floors
                .IgnoreQueryFilters()
                .Where(f => f.Name == request.Name && f.Id != request.Id)
                .Select(f => new { f.IsDeleted })
                .FirstOrDefault();

            if (sameName != null)
                throw new ConflictException(sameName.IsDeleted
                    ? $"'{request.Name}' adlı mərtəbə arxivdədir. Başqa ad seçin və ya həmin mərtəbəni arxivdən bərpa edin."
                    : $"'{request.Name}' adlı mərtəbə artıq mövcuddur.");

            var oldName = floor.Name;
            floor.Name = request.Name;
            floor.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);


            var changes = new AuditChangeList().Diff("Ad", oldName, floor.Name);
            if (changes.Count > 0)
                await _mediator.Publish(
                    new AuditNotification(AuditEntityTypes.Floor, floor.Id, floor.Name, AuditActions.Updated, changes.Items),
                    cancellationToken);

            return new FloorResponse(floor.Id, floor.Name);
        }
    }
}
