using FluentValidation;

namespace MeetingRoomSystem.Modules.Identity.Features.Users.Commands.ChangeMyPassword
{
    public class ChangeMyPasswordCommandValidator : AbstractValidator<ChangeMyPasswordCommand>
    {
        public ChangeMyPasswordCommandValidator()
        {
            RuleFor(x => x.CurrentPassword)
                .NotEmpty().WithMessage("Cari parol tələb olunur.");
            RuleFor(x => x.NewPassword)
                .MinimumLength(6).WithMessage("Parol ən azı 6 simvoldan ibarət olmalıdır.")
                .Matches("[0-9]").WithMessage("Parolda ən azı bir rəqəm istifadə olunmalıdır.")
                .Matches("[a-z]").WithMessage("Parolda ən azı bir kiçik hərf istifadə olunmalıdır.")
                .NotEqual(x => x.CurrentPassword).WithMessage("Yeni parol cari paroldan fərqli olmalıdır.");
            RuleFor(x => x.ConfirmNewPassword)
                .Equal(x => x.NewPassword).WithMessage("Parollar üst-üstə düşmür.");
        }
    }
}