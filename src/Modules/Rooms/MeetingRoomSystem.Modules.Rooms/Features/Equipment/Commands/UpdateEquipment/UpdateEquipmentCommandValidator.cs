using FluentValidation;
using MeetingRoomSystem.Modules.Rooms.Entities;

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

            var allRoomTypeFlags = (1 << Enum.GetValues<RoomType>().Length) - 1;
            RuleFor(x => x.DefaultRoomTypes)
                .InclusiveBetween(0, allRoomTypeFlags)
                .WithMessage("Otaq növləri düzgün göndərilməyib.");

            var allTierFlags = (1 << Enum.GetValues<RoomTier>().Length) - 1;
            RuleFor(x => x.DefaultTiers)
                .InclusiveBetween(0, allTierFlags)
                .WithMessage("Səviyyələr düzgün göndərilməyib.");
        }
    }
}
