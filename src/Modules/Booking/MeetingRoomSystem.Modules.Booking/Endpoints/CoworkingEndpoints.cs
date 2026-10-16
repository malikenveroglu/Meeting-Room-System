using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MeetingRoomSystem.Modules.Booking.Features.Coworking.Commands.SubscribeCoworking;
using MeetingRoomSystem.Modules.Booking.Features.Coworking.Queries.GetCoworkingQr;
using MeetingRoomSystem.Modules.Booking.Features.Coworking.Queries.VerifyCoworkingQr;
using MeetingRoomSystem.Modules.Identity.Features.Users.Queries.GetUserById;

namespace MeetingRoomSystem.Modules.Booking.Endpoints
{
    public static class CoworkingEndpoints
    {
        public static void MapCoworkingEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/coworking").WithTags("Coworking");

            group.MapPost("/subscribe", Subscribe).RequireAuthorization();
            group.MapGet("/subscriptions/{bookingId:long}/qr", GetQr).RequireAuthorization();

            group.MapGet("/verify/{token}", Verify).AllowAnonymous();
        }

        private static async Task<IResult> Subscribe(SubscribeCoworkingRequest request, ClaimsPrincipal user, IMediator mediator)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var profile = await mediator.Send(new GetUserByIdQuery(userId));
            var userName = $"{profile.Name} {profile.Surname}".Trim();
            if (userName.Length == 0) userName = user.FindFirstValue(ClaimTypes.Name) ?? userId;

            var result = await mediator.Send(new SubscribeCoworkingCommand(
                request.RoomId, request.Months, request.StartDate, userId, userName));

            return Results.Created($"/api/bookings/{result.Id}", result);
        }

        private static async Task<IResult> GetQr(long bookingId, ClaimsPrincipal user, IMediator mediator)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await mediator.Send(new GetCoworkingQrQuery(bookingId, userId, user.IsInRole("Admin")));
            return Results.Ok(result);
        }

        private static async Task<IResult> Verify(string token, IMediator mediator)
        {
            var result = await mediator.Send(new VerifyCoworkingQrQuery(token));
            return Results.Ok(result);
        }
    }
}
