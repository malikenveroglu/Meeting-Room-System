using FluentValidation;
using MeetingRoomSystem.Modules.Identity.DTOs;

namespace MeetingRoomSystem.Modules.Identity.Validators
{
    public class RegisterDtoValidator : AbstractValidator<RegisterDto>
    {
        public RegisterDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Ad tələb olunur.")
                .MaximumLength(40).WithMessage("Ad 40 simvoldan uzun ola bilməz.");
            RuleFor(x => x.Surname)
                .NotEmpty().WithMessage("Soyad tələb olunur.")
                .MaximumLength(40).WithMessage("Soyad 40 simvoldan uzun ola bilməz.");
            RuleFor(x => x.Username)
                .NotEmpty().WithMessage("İstifadəçi adı tələb olunur.")
                .MaximumLength(50).WithMessage("İstifadəçi adı 50 simvoldan uzun ola bilməz.");
            RuleFor(x => x.Email).NotEmpty().EmailAddress().WithMessage("Düzgün email daxil edin.");
            RuleFor(x => x.Company)
                .MaximumLength(100).WithMessage("Şirkət adı 100 simvoldan uzun ola bilməz.");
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
