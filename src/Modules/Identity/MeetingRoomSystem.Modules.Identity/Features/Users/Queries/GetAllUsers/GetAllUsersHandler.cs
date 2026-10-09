using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Identity.DTOs;
using MeetingRoomSystem.Modules.Identity.Entities;
using MeetingRoomSystem.Modules.Identity.Options;
using MeetingRoomSystem.Shared.Models;

namespace MeetingRoomSystem.Modules.Identity.Features.Users.Queries.GetAllUsers
{
    public class GetAllUsersHandler : IRequestHandler<GetAllUsersQuery, PagedResult<UserDto>>
    {
        private readonly UserManager<AppUser> _userManager;

        public GetAllUsersHandler(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<PagedResult<UserDto>> Handle(GetAllUsersQuery request, CancellationToken cancellationToken)
        {
            var query = _userManager.Users.Where(u => !u.IsDeleted);

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim();
                query = query.Where(u =>
                    EF.Functions.Like(u.Name, $"%{search}%") ||
                    EF.Functions.Like(u.Surname, $"%{search}%") ||
                    EF.Functions.Like(u.UserName!, $"%{search}%") ||
                    EF.Functions.Like(u.Email!, $"%{search}%") ||
                    EF.Functions.Like(u.Company!, $"%{search}%"));
            }

            if (request.Blocked.HasValue)
            {
                var threshold = UserBlocking.BlockedThreshold;
                query = request.Blocked.Value
                    ? query.Where(u => u.LockoutEnd != null && u.LockoutEnd >= threshold)
                    : query.Where(u => u.LockoutEnd == null || u.LockoutEnd < threshold);
            }

            var page = request.Page < 1 ? 1 : request.Page;
            var pageSize = request.PageSize < 1 ? 10 : Math.Min(request.PageSize, 1000);

            var totalCount = await query.CountAsync(cancellationToken);

            var users = await query
                .OrderBy(u => u.Name).ThenBy(u => u.Surname)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            var admins = await _userManager.GetUsersInRoleAsync(AppRoles.Admin);
            var adminIds = admins.Select(a => a.Id).ToHashSet();

            var items = users
                .Select(user => new UserDto(
                    user.Id, user.Name, user.Surname, user.Email!,
                    adminIds.Contains(user.Id) ? AppRoles.Admin : AppRoles.Employee,
                    UserBlocking.IsBlocked(user),
                    user.Company))
                .ToList();

            return new PagedResult<UserDto>(items, page, pageSize, totalCount);
        }
    }
}