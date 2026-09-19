using FluentValidation;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.CreateEquipment
{
    public class CreateEquipmentCommandValidator : AbstractValidator<CreateEquipmentCommand>
    {
        public CreateEquipmentCommandValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Avadanlıq adı tələb olunur.")
                .MaximumLength(100).WithMessage("Avadanlıq adı 100 simvoldan uzun ola bilməz.");
        }
    }
}
