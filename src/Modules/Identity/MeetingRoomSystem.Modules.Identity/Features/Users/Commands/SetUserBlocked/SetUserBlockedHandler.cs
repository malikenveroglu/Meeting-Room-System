using MediatR;
using Microsoft.AspNetCore.Identity;
using MeetingRoomSystem.Modules.Identity.DTOs;
using MeetingRoomSystem.Modules.Identity.Entities;
using MeetingRoomSystem.Modules.Identity.Options;
using MeetingRoomSystem.Shared.Contracts;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Identity.Features.Users.Commands.SetUserBlocked
{
    public class SetUserBlockedHandler : IRequestHandler<SetUserBlockedCommand, UserDto>
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IMediator _mediator;

        public SetUserBlockedHandler(UserManager<AppUser> userManager, IMediator mediator)
        {
            _userManager = userManager;
            _mediator = mediator;
        }

        public async Task<UserDto> Handle(SetUserBlockedCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByIdAsync(request.UserId);
            if (user == null || user.IsDeleted)
                throw new NotFoundException("İstifadəçi tapılmadı.");

            if (request.Block)
            {
                if (user.Id == request.RequestedByUserId)
                    throw new ConflictException("Öz hesabınızı bloklaya bilməzsiniz.");

                if (await _userManager.IsInRoleAsync(user, AppRoles.Admin))
                    throw new ConflictException("Admin hesabını bloklamaq olmaz.");
            }

            await _userManager.SetLockoutEnabledAsync(user, true);

            var result = await _userManager.SetLockoutEndDateAsync(user, request.Block ? UserBlocking.BlockedUntil : null);
            if (!result.Succeeded)
                throw new ConflictException(string.Join(", ", result.Errors.Select(e => e.Description)));

            if (!request.Block)
                await _userManager.ResetAccessFailedCountAsync(user);

            var fullName = $"{user.Name} {user.Surname}".Trim();
            await _mediator.Publish(
                new AuditNotification(
                    AuditEntityTypes.User, 0, string.IsNullOrWhiteSpace(fullName) ? user.Email! : $"{fullName} ({user.Email})",
                    request.Block ? AuditActions.Blocked : AuditActions.Unblocked, Array.Empty<AuditChange>(), user.Id),
                cancellationToken);

            var roles = await _userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault() ?? AppRoles.Employee;

            return new UserDto(user.Id, user.Name, user.Surname, user.Email!, role, UserBlocking.IsBlocked(user), user.Company);
        }
    }
}