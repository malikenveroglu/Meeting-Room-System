using MediatR;
using Microsoft.AspNetCore.Identity;
using MeetingRoomSystem.Modules.Identity.DTOs;
using MeetingRoomSystem.Modules.Identity.Entities;
using MeetingRoomSystem.Modules.Identity.Options;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Identity.Features.Users.Queries.GetUserById
{
    public class GetUserByIdHandler : IRequestHandler<GetUserByIdQuery, UserDto>
    {
        private readonly UserManager<AppUser> _userManager;

        public GetUserByIdHandler(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<UserDto> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByIdAsync(request.Id);
            if (user == null || user.IsDeleted)
                throw new NotFoundException("İstifadəçi tapılmadı.");

            var roles = await _userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault() ?? AppRoles.Employee;

            return new UserDto(user.Id, user.Name, user.Surname, user.Email!, role, UserBlocking.IsBlocked(user), user.Company, user.AvatarUrl);
        }
    }
}