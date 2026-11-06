using FluentValidation;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.HardDeleteEquipment
{
    public class HardDeleteEquipmentCommandValidator : AbstractValidator<HardDeleteEquipmentCommand>
    {
        public HardDeleteEquipmentCommandValidator()
        {
            RuleFor(x => x.Id).GreaterThan(0);
        }
    }
}