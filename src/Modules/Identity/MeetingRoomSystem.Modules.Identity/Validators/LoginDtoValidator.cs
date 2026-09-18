using FluentValidation;
using MeetingRoomSystem.Modules.Identity.DTOs;

namespace MeetingRoomSystem.Modules.Identity.Validators
{
    public class LoginDtoValidator : AbstractValidator<LoginDto>
    {
        public LoginDtoValidator()
        {
            RuleFor(x => x.UserName).NotEmpty().WithMessage("İstifadəçi adı tələb olunur.");
            RuleFor(x => x.Password).NotEmpty().WithMessage("Parol tələb olunur.");
        }
    }
}
