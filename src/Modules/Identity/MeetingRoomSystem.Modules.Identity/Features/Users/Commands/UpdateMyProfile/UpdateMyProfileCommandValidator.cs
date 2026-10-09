using FluentValidation;

namespace MeetingRoomSystem.Modules.Identity.Features.Users.Commands.UpdateMyProfile
{
    public class UpdateMyProfileCommandValidator : AbstractValidator<UpdateMyProfileCommand>
    {
        public UpdateMyProfileCommandValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Ad tələb olunur.")
                .MaximumLength(40).WithMessage("Ad 40 simvoldan uzun ola bilməz.");
            RuleFor(x => x.Surname)
                .NotEmpty().WithMessage("Soyad tələb olunur.")
                .MaximumLength(40).WithMessage("Soyad 40 simvoldan uzun ola bilməz.");
            RuleFor(x => x.Company)
                .MaximumLength(100).WithMessage("Şirkət adı 100 simvoldan uzun ola bilməz.");
        }
    }
}