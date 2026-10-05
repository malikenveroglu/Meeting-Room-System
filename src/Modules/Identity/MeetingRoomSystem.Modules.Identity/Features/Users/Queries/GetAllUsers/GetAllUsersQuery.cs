using MediatR;
using MeetingRoomSystem.Modules.Identity.DTOs;
using MeetingRoomSystem.Shared.Models;

namespace MeetingRoomSystem.Modules.Identity.Features.Users.Queries.GetAllUsers
{
    public record GetAllUsersQuery(
        string? Search = null,
        int Page = 1,
        int PageSize = 10,
        bool? Blocked = null) : IRequest<PagedResult<UserDto>>;
}