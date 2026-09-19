using FluentValidation;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.UpdateEquipment
{
    public class UpdateEquipmentCommandValidator : AbstractValidator<UpdateEquipmentCommand>
    {
        public UpdateEquipmentCommandValidator()
        {
            RuleFor(x => x.Id).GreaterThan(0);
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Avadanlıq adı tələb olunur.")
                .MaximumLength(100).WithMessage("Avadanlıq adı 100 simvoldan uzun ola bilməz.");
        }
    }
}
