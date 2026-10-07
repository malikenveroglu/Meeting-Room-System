using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.CreateRoom;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetRoomById
{
    public class GetRoomByIdHandler : IRequestHandler<GetRoomByIdQuery, RoomResponse>
    {
        private readonly IRoomsDbContext _context;

        public GetRoomByIdHandler(IRoomsDbContext context)
        {
            _context = context;
        }

        public async Task<RoomResponse> Handle(GetRoomByIdQuery request, CancellationToken cancellationToken)
        {
            var room = await _context.Rooms
                .Include(r => r.Floor)
                .Include(r => r.RoomEquipments)
                    .ThenInclude(re => re.Equipment)
                .Include(r => r.Photos)
                .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);

            if (room == null)
                throw new NotFoundException("Otaq tapılmadı.");

            return new RoomResponse(
                    room.Id,
                    room.Name,
                    room.Capacity,
                    room.FloorId,
                    room.Floor.Name,
                    room.RoomEquipments.Select(re => new EquipmentItem(re.Equipment.Id, re.Equipment.Name)).ToList(),
                    room.Tier,
                    room.Type,
                    room.PricePerHour,
                    room.PricePerMonth,
                    room.Photos.Select(p => new RoomPhotoResponse(p.Id, p.PhotoUrl, p.IsMain)).ToList()
                );
        }
    }
}