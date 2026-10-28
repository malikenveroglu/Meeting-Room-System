using FluentValidation;
using MeetingRoomSystem.Modules.Identity.DTOs;

namespace MeetingRoomSystem.Modules.Identity.Validators
{
    public class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
    {
        public ResetPasswordRequestValidator()
        {
            RuleFor(x => x.UserId).NotEmpty().WithMessage("Link etibarsızdır. Yeni link istəyin.");
            RuleFor(x => x.Token).NotEmpty().WithMessage("Link etibarsızdır. Yeni link istəyin.");
            RuleFor(x => x.NewPassword)
                .NotEmpty().WithMessage("Yeni parol tələb olunur.")
                .MinimumLength(6).WithMessage("Parol ən azı 6 simvoldan ibarət olmalıdır.")
                .Matches("[0-9]").WithMessage("Parolda ən azı bir rəqəm istifadə olunmalıdır.")
                .Matches("[a-z]").WithMessage("Parolda ən azı bir kiçik hərf istifadə olunmalıdır.");
            RuleFor(x => x.ConfirmNewPassword)
                .Equal(x => x.NewPassword)
                .WithMessage("Parollar üst-üstə düşmür.");
        }
    }
}
