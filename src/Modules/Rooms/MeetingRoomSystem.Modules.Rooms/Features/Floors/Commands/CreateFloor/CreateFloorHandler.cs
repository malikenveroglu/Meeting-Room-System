using MediatR;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Shared.Exceptions;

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
            var exists = _context.Floors.Any(f => f.Name == request.Name);
            if (exists)
                throw new ConflictException($"'{request.Name}' adlı mərtəbə artıq mövcuddur.");

            var floor = new Floor { Name = request.Name };
            _context.Floors.Add(floor);
            await _context.SaveChangesAsync(cancellationToken);

            return new FloorResponse(floor.Id, floor.Name);
        }
    }
}
