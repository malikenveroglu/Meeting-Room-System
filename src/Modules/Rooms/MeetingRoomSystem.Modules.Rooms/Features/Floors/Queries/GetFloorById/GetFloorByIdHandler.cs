using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.CreateFloor;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Queries.GetFloorById
{
    public class GetFloorByIdHandler : IRequestHandler<GetFloorByIdQuery, FloorResponse>
    {
        private readonly IRoomsDbContext _context;

        public GetFloorByIdHandler(IRoomsDbContext context)
        {
            _context = context;
        }

        public async Task<FloorResponse> Handle(GetFloorByIdQuery request, CancellationToken cancellationToken)
        {
            var floor = await _context.Floors.FirstOrDefaultAsync(f => f.Id == request.Id, cancellationToken);
            if (floor == null)
                throw new NotFoundException("Mərtəbə tapılmadı.");

            return new FloorResponse(floor.Id, floor.Name);
        }
    }
}