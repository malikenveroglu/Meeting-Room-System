using MediatR;
using Microsoft.AspNetCore.Identity;
using MeetingRoomSystem.Modules.Identity.DTOs;
using MeetingRoomSystem.Modules.Identity.Entities;
using MeetingRoomSystem.Modules.Identity.Options;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Identity.Features.Users.Commands.UpdateMyProfile
{
    public class UpdateMyProfileHandler : IRequestHandler<UpdateMyProfileCommand, UserDto>
    {
        private readonly UserManager<AppUser> _userManager;

        public UpdateMyProfileHandler(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<UserDto> Handle(UpdateMyProfileCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByIdAsync(request.UserId);
            if (user == null || user.IsDeleted)
                throw new NotFoundException("İstifadəçi tapılmadı.");

            user.Name = request.Name.Trim();
            user.Surname = request.Surname.Trim();
            user.Company = string.IsNullOrWhiteSpace(request.Company) ? null : request.Company.Trim();

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
                throw new ConflictException(string.Join(", ", result.Errors.Select(e => e.Description)));

            var roles = await _userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault() ?? AppRoles.Employee;

            return new UserDto(user.Id, user.Name, user.Surname, user.Email!, role, UserBlocking.IsBlocked(user), user.Company, user.AvatarUrl);
        }
    }
}