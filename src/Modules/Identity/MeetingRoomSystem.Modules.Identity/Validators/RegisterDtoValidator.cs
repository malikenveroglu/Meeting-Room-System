using FluentValidation;
using MeetingRoomSystem.Modules.Identity.DTOs;

namespace MeetingRoomSystem.Modules.Identity.Validators
{
    public class RegisterDtoValidator : AbstractValidator<RegisterDto>
    {
        public RegisterDtoValidator()
        {
            RuleFor(x => x.Name).NotEmpty().WithMessage("Ad tələb olunur.");
            RuleFor(x => x.Surname).NotEmpty().WithMessage("Soyad tələb olunur.");
            RuleFor(x => x.Username).NotEmpty().WithMessage("İstifadəçi adı tələb olunur.");
            RuleFor(x => x.Email).NotEmpty().EmailAddress().WithMessage("Düzgün email daxil edin.");
            RuleFor(x => x.Password)
                .MinimumLength(6).WithMessage("Parol ən azı 6 simvoldan ibarət olmalıdır.")
                .Matches("[0-9]").WithMessage("Parolda ən azı bir rəqəm istifadə olunmalıdır.")
                .Matches("[a-z]").WithMessage("Parolda ən azı bir kiçik hərf istifadə olunmalıdır.");
            RuleFor(x => x.ConfirmPassword)
                .Equal(x => x.Password)
                .WithMessage("Parollar üst-üstə düşmür.");
        }
    }
}
