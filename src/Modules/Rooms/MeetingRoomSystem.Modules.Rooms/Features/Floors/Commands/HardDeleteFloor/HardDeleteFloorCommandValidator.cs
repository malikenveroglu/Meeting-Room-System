using FluentValidation;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.HardDeleteFloor
{
    public class HardDeleteFloorCommandValidator : AbstractValidator<HardDeleteFloorCommand>
    {
        public HardDeleteFloorCommandValidator()
        {
            RuleFor(x => x.Id).GreaterThan(0);
        }
    }
}