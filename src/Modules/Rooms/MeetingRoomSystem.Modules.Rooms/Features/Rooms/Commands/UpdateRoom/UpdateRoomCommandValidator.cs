using FluentValidation;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.UpdateRoom
{
    public class UpdateRoomCommandValidator : AbstractValidator<UpdateRoomCommand>
    {
        public UpdateRoomCommandValidator()
        {
            RuleFor(x => x.Id).GreaterThan(0);

            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Otaq adı tələb olunur.")
                .MaximumLength(150).WithMessage("Otaq adı 150 simvoldan uzun ola bilməz.");

            RuleFor(x => x.Capacity)
                .GreaterThan(0).WithMessage("Tutum 0-dan böyük olmalıdır.");

            RuleFor(x => x.FloorId)
                .GreaterThan(0).WithMessage("Mərtəbə seçilməlidir.");

            RuleForEach(x => x.EquipmentIds)
                .GreaterThan(0);

            RuleFor(x => x.Tier)
                .IsInEnum().WithMessage("Tier Standard, Premium və ya VIP olmalıdır.");
        }
    }
}