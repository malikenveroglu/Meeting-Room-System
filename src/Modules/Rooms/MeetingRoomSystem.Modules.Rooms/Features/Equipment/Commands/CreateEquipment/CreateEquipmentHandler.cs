using MediatR;
using MeetingRoomSystem.Shared.Contracts;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Shared.Exceptions;
using Microsoft.EntityFrameworkCore;
using EquipmentEntity = MeetingRoomSystem.Modules.Rooms.Entities.Equipment;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.CreateEquipment
{
    public class CreateEquipmentHandler : IRequestHandler<CreateEquipmentCommand, EquipmentResponse>
    {
        private readonly IRoomsDbContext _context;
        private readonly IMediator _mediator;

        public CreateEquipmentHandler(IRoomsDbContext context, IMediator mediator)
        {
            _mediator = mediator;
            _context = context;
        }

        public async Task<EquipmentResponse> Handle(CreateEquipmentCommand request, CancellationToken cancellationToken)
        {
            var sameName = _context.Equipment
                .IgnoreQueryFilters()
                .Where(e => e.Name == request.Name)
                .Select(e => new { e.IsDeleted })
                .FirstOrDefault();

            if (sameName != null)
                throw new ConflictException(sameName.IsDeleted
                    ? $"'{request.Name}' adlı avadanlıq arxivdədir. Yenisini yaratmaq əvəzinə arxivdən bərpa edin."
                    : $"'{request.Name}' adlı avadanlıq artıq mövcuddur.");

            var equipment = new EquipmentEntity
            {
                Name = request.Name,
                DefaultRoomTypes = request.DefaultRoomTypes,
                DefaultTiers = request.DefaultTiers
            };

            _context.Equipment.Add(equipment);
            await _context.SaveChangesAsync(cancellationToken);


            var createChanges = new AuditChangeList()
                .Set("Ad", equipment.Name)
                .Set("Otaq növləri", EquipmentAuditText.Types(equipment.DefaultRoomTypes))
                .Set("Səviyyələr", EquipmentAuditText.Tiers(equipment.DefaultTiers));
            await _mediator.Publish(
                new AuditNotification(AuditEntityTypes.Equipment, equipment.Id, equipment.Name, AuditActions.Created, createChanges.Items),
                cancellationToken);

            return new EquipmentResponse(equipment.Id, equipment.Name, equipment.PhotoUrl, equipment.DefaultRoomTypes, equipment.DefaultTiers);
        }
    }
}
