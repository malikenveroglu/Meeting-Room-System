using FluentValidation;

namespace MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.CreateFloor
{
    public class CreateFloorCommandValidator : AbstractValidator<CreateFloorCommand>
    {
        public CreateFloorCommandValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Mərtəbə adı tələb olunur.")
                .MaximumLength(100).WithMessage("Mərtəbə adı 100 simvoldan uzun ola bilməz.");
        }
    }
}
