using MediatR;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Shared.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.CreateFloor
{
    public class CreateFloorHandler : IRequestHandler<CreateFloorCommand, FloorResponse>
    {
        private readonly IRoomsDbContext _context;

        public CreateFloorHandler(IRoomsDbContext context)
        {
            _context = context;
        }

        public async Task<FloorResponse> Handle(CreateFloorCommand request, CancellationToken cancellationToken)
        {
            var sameName = _context.Floors
                .IgnoreQueryFilters()
                .Where(f => f.Name == request.Name)
                .Select(f => new { f.IsDeleted })
                .FirstOrDefault();

            if (sameName != null)
                throw new ConflictException(sameName.IsDeleted
                    ? $"'{request.Name}' adlı mərtəbə arxivdədir. Yenisini yaratmaq əvəzinə arxivdən bərpa edin."
                    : $"'{request.Name}' adlı mərtəbə artıq mövcuddur.");

            var floor = new Floor { Name = request.Name };
            _context.Floors.Add(floor);
            await _context.SaveChangesAsync(cancellationToken);

            return new FloorResponse(floor.Id, floor.Name);
        }
    }
}
