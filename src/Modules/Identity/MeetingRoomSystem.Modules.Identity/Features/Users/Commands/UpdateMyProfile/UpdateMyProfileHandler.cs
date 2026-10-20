using MediatR;
using Microsoft.AspNetCore.Identity;
using MeetingRoomSystem.Modules.Identity.DTOs;
using MeetingRoomSystem.Modules.Identity.Entities;
using MeetingRoomSystem.Modules.Identity.Options;
using MeetingRoomSystem.Shared.Contracts;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Identity.Features.Users.Commands.UpdateMyProfile
{
    public class UpdateMyProfileHandler : IRequestHandler<UpdateMyProfileCommand, UserDto>
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IMediator _mediator;

        public UpdateMyProfileHandler(UserManager<AppUser> userManager, IMediator mediator)
        {
            _userManager = userManager;
            _mediator = mediator;
        }

        public async Task<UserDto> Handle(UpdateMyProfileCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByIdAsync(request.UserId);
            if (user == null || user.IsDeleted)
                throw new NotFoundException("İstifadəçi tapılmadı.");

            var oldFullName = $"{user.Name} {user.Surname}".Trim();

            user.Name = request.Name.Trim();
            user.Surname = request.Surname.Trim();
            user.Company = string.IsNullOrWhiteSpace(request.Company) ? null : request.Company.Trim();

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
                throw new ConflictException(string.Join(", ", result.Errors.Select(e => e.Description)));

            var newFullName = $"{user.Name} {user.Surname}".Trim();
            if (!string.Equals(oldFullName, newFullName, StringComparison.Ordinal))
                await _mediator.Publish(new UserRenamedNotification(user.Id, oldFullName, newFullName), cancellationToken);

            var roles = await _userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault() ?? AppRoles.Employee;

            return new UserDto(user.Id, user.Name, user.Surname, user.Email!, role, UserBlocking.IsBlocked(user), user.Company, user.AvatarUrl);
        }
    }
}