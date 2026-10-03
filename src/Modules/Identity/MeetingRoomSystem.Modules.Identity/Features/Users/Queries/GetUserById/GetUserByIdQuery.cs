using MediatR;
using MeetingRoomSystem.Modules.Identity.DTOs;

namespace MeetingRoomSystem.Modules.Identity.Features.Users.Queries.GetUserById
{
    public record GetUserByIdQuery(string Id) : IRequest<UserDto>;
}