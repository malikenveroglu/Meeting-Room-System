using FluentValidation;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.UpdateFloor
{
    public class UpdateFloorCommandValidator : AbstractValidator<UpdateFloorCommand>
    {
        public UpdateFloorCommandValidator()
        {
            RuleFor(x => x.Id).GreaterThan(0);
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Mərtəbə adı tələb olunur.")
                .MaximumLength(100).WithMessage("Mərtəbə adı 100 simvoldan uzun ola bilməz.");
        }
    }
}
