using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MeetingRoomSystem.Modules.Booking.Features.Coworking.Commands.AdminCreateSubscription;
using MeetingRoomSystem.Modules.Booking.Features.Coworking.Commands.FreezeSubscription;
using MeetingRoomSystem.Modules.Booking.Features.Coworking.Commands.ResendSubscriptionQr;
using MeetingRoomSystem.Modules.Booking.Features.Coworking.Commands.SubscribeCoworking;
using MeetingRoomSystem.Modules.Booking.Features.Coworking.Commands.UnfreezeSubscription;
using MeetingRoomSystem.Modules.Booking.Features.Coworking.Commands.UpgradeSubscription;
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
            group.MapPost("/subscriptions/{bookingId:long}/freeze", Freeze).RequireAuthorization();
            group.MapPost("/subscriptions/{bookingId:long}/unfreeze", Unfreeze).RequireAuthorization();
            group.MapPost("/subscriptions/{bookingId:long}/upgrade", Upgrade).RequireAuthorization();
            group.MapPost("/admin/subscribe", AdminSubscribe)
                .RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapPost("/subscriptions/{bookingId:long}/resend-qr", ResendQr)
                .RequireAuthorization(p => p.RequireRole("Admin"));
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

        private static async Task<IResult> Freeze(long bookingId, ClaimsPrincipal user, IMediator mediator)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await mediator.Send(new FreezeSubscriptionCommand(bookingId, userId, user.IsInRole("Admin")));
            return Results.Ok(result);
        }

        private static async Task<IResult> Unfreeze(long bookingId, ClaimsPrincipal user, IMediator mediator)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await mediator.Send(new UnfreezeSubscriptionCommand(bookingId, userId, user.IsInRole("Admin")));
            return Results.Ok(result);
        }

        private static async Task<IResult> Upgrade(long bookingId, UpgradeSubscriptionRequest request, ClaimsPrincipal user, IMediator mediator)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await mediator.Send(new UpgradeSubscriptionCommand(bookingId, request.Months, userId));
            return Results.Ok(result);
        }

        private static async Task<IResult> AdminSubscribe(AdminCreateSubscriptionRequest request, IMediator mediator)
        {
            var result = await mediator.Send(new AdminCreateSubscriptionCommand(
                request.RoomId, request.UserId, request.Months, request.StartDate, request.PaymentMethod));
            return Results.Created($"/api/bookings/{result.Id}", result);
        }

        private static async Task<IResult> ResendQr(long bookingId, IMediator mediator)
        {
            await mediator.Send(new ResendSubscriptionQrCommand(bookingId));
            return Results.Ok(new { sent = true });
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
