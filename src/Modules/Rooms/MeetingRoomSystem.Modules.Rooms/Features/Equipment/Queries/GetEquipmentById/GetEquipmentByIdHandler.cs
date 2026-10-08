using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.CreateEquipment;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Queries.GetEquipmentById
{
    public class GetEquipmentByIdHandler : IRequestHandler<GetEquipmentByIdQuery, EquipmentResponse>
    {
        private readonly IRoomsDbContext _context;

        public GetEquipmentByIdHandler(IRoomsDbContext context)
        {
            _context = context;
        }

        public async Task<EquipmentResponse> Handle(GetEquipmentByIdQuery request, CancellationToken cancellationToken)
        {
            var equipment = await _context.Equipment.FirstOrDefaultAsync(e => e.Id == request.Id, cancellationToken);
            if (equipment == null)
                throw new NotFoundException("Avadanlıq tapılmadı.");

            return new EquipmentResponse(equipment.Id, equipment.Name, equipment.PhotoUrl, equipment.DefaultRoomTypes, equipment.DefaultTiers);
        }
    }
}