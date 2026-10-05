using MediatR;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.CreateFloor;
using MeetingRoomSystem.Shared.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.UpdateFloor
{
    public class UpdateFloorHandler : IRequestHandler<UpdateFloorCommand, FloorResponse>
    {
        private readonly IRoomsDbContext _context;

        public UpdateFloorHandler(IRoomsDbContext context)
        {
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

            floor.Name = request.Name;
            floor.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            return new FloorResponse(floor.Id, floor.Name);
        }
    }
}
