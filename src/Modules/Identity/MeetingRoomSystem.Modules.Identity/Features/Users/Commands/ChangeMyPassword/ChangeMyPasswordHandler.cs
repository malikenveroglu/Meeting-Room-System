using MediatR;
using Microsoft.AspNetCore.Identity;
using MeetingRoomSystem.Modules.Identity.Entities;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Identity.Features.Users.Commands.ChangeMyPassword
{
    public class ChangeMyPasswordHandler : IRequestHandler<ChangeMyPasswordCommand, Unit>
    {
        private readonly UserManager<AppUser> _userManager;

        public ChangeMyPasswordHandler(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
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

            return Unit.Value;
        }
    }
}