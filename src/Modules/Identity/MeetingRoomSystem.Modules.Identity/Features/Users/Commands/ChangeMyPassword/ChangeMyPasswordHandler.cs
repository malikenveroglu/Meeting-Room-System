using MediatR;
using Microsoft.AspNetCore.Identity;
using MeetingRoomSystem.Modules.Identity.Entities;
using MeetingRoomSystem.Shared.Email;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Identity.Features.Users.Commands.ChangeMyPassword
{
    public class ChangeMyPasswordHandler : IRequestHandler<ChangeMyPasswordCommand, Unit>
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IEmailSender _emailSender;

        public ChangeMyPasswordHandler(UserManager<AppUser> userManager, IEmailSender emailSender)
        {
            _userManager = userManager;
            _emailSender = emailSender;
        }

        public async Task<Unit> Handle(ChangeMyPasswordCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByIdAsync(request.UserId);
            if (user == null || user.IsDeleted)
                throw new NotFoundException("İstifadəçi tapılmadı.");

            var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
            if (!result.Succeeded)
            {
                if (result.Errors.Any(e => e.Code == "PasswordMismatch"))
                    throw new ArgumentException("Cari parol yanlışdır.");

                throw new ArgumentException(string.Join(", ", result.Errors.Select(e => e.Description)));
            }

            if (!string.IsNullOrWhiteSpace(user.Email))
                await _emailSender.EnqueueAsync(EmailTemplates.PasswordChanged(user.Email, user.Name), cancellationToken);

            return Unit.Value;
        }
    }
}