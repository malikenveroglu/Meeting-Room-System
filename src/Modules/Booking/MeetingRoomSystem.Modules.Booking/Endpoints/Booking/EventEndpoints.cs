using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Events;
using MeetingRoomSystem.Modules.Booking.Services.Events;
using MeetingRoomSystem.Modules.Identity.Features.Users.Queries.GetUserById;

namespace MeetingRoomSystem.Modules.Booking.Endpoints
{
    public static class EventEndpoints
    {
        public record EventDemoCompleteRequest(bool Success);

        public static void MapEventEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/events").WithTags("Events");

            group.MapGet("/", ListPublic).AllowAnonymous();
            group.MapGet("/{id:long}", GetPublic).AllowAnonymous();
            group.MapGet("/tickets/verify/{token}", VerifyTicket).AllowAnonymous();

            group.MapGet("/{id:long}/seats", GetSeats).RequireAuthorization();
            group.MapPost("/{id:long}/orders", CreateOrder).RequireAuthorization();
            group.MapGet("/orders/{orderId:long}", GetOrder).RequireAuthorization();
            group.MapPost("/orders/{orderId:long}/demo-complete", CompleteDemo).RequireAuthorization();
            group.MapPost("/orders/{orderId:long}/resend", ResendTickets).RequireAuthorization();
            group.MapGet("/my-tickets", MyTickets).RequireAuthorization();

            var admin = group.MapGroup("/admin").RequireAuthorization(p => p.RequireRole("Admin"));
            admin.MapGet("/", AdminList);
            admin.MapGet("/revenue", AdminRevenue);
            admin.MapGet("/{id:long}", AdminGet);
            admin.MapPost("/", AdminCreate);
            admin.MapPut("/{id:long}", AdminUpdate);
            admin.MapPost("/{id:long}/cancel", AdminCancel);
            admin.MapPost("/{id:long}/image", AdminUploadImage).DisableAntiforgery();
            admin.MapDelete("/{id:long}/image", AdminDeleteImage);
            admin.MapPost("/{id:long}/check-in", AdminCheckIn);
            admin.MapPost("/{id:long}/tickets/{ticketId:long}/undo-check-in", AdminUndoCheckIn);
        }

        private static string UserId(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier)!;

        private static bool IsSignedIn(ClaimsPrincipal user) => user.Identity?.IsAuthenticated == true;


        private static async Task<IResult> ListPublic(ClaimsPrincipal user, IEventService events, CancellationToken ct)
            => Results.Ok(await events.ListPublicAsync(IsSignedIn(user), ct));

        private static async Task<IResult> GetPublic(long id, ClaimsPrincipal user, IEventService events, CancellationToken ct)
            => Results.Ok(await events.GetPublicAsync(id, IsSignedIn(user), ct));

        private static async Task<IResult> VerifyTicket(string token, IEventService events, CancellationToken ct)
            => Results.Ok(await events.VerifyTicketAsync(token, ct));


        private static async Task<IResult> GetSeats(long id, IEventService events, CancellationToken ct)
            => Results.Ok(await events.GetSeatMapAsync(id, ct));

        private static async Task<IResult> CreateOrder(
            long id, CreateEventOrderRequest request, ClaimsPrincipal user, IMediator mediator, IEventService events, CancellationToken ct)
        {
            var userId = UserId(user);

            var profile = await mediator.Send(new GetUserByIdQuery(userId), ct);
            var name = $"{profile.Name} {profile.Surname}".Trim();
            if (name.Length == 0) name = user.FindFirstValue(ClaimTypes.Name) ?? userId;

            var order = await events.CreateOrderAsync(id, userId, name, profile.Email, request, ct);
            return Results.Created($"/api/events/orders/{order.Id}", order);
        }

        private static async Task<IResult> GetOrder(long orderId, ClaimsPrincipal user, IEventService events, CancellationToken ct)
            => Results.Ok(await events.GetOrderAsync(orderId, UserId(user), user.IsInRole("Admin"), ct));

        private static async Task<IResult> CompleteDemo(
            long orderId, EventDemoCompleteRequest request, ClaimsPrincipal user, IEventService events, CancellationToken ct)
            => Results.Ok(await events.CompleteDemoAsync(orderId, request.Success, UserId(user), user.IsInRole("Admin"), ct));

        private static async Task<IResult> ResendTickets(long orderId, ClaimsPrincipal user, IEventService events, CancellationToken ct)
        {
            var sent = await events.ResendOrderTicketsAsync(orderId, UserId(user), user.IsInRole("Admin"), ct);
            return sent
                ? Results.Ok(new { sent = true })
                : Results.Json(new { error = "Bilet e-poçtu göndərilə bilmədi. Bir az sonra yenidən cəhd edin." }, statusCode: 502);
        }

        private static async Task<IResult> MyTickets(ClaimsPrincipal user, IEventService events, CancellationToken ct)
            => Results.Ok(await events.GetMyTicketsAsync(UserId(user), ct));


        private static async Task<IResult> AdminList(
            IEventAdminService admin, CancellationToken ct,
            string? search = null, EventStatus? status = null, DateTime? from = null, DateTime? to = null,
            int page = 1, int pageSize = 20)
            => Results.Ok(await admin.ListAsync(search, status, from, to, page, pageSize, ct));

        private static async Task<IResult> AdminRevenue(
            IEventAdminService admin, CancellationToken ct, DateTime? from = null, DateTime? to = null)
            => Results.Ok(await admin.GetRevenueAsync(from, to, ct));

        private static async Task<IResult> AdminGet(long id, IEventAdminService admin, CancellationToken ct)
            => Results.Ok(await admin.GetAsync(id, ct));

        private static async Task<IResult> AdminCreate(
            SaveEventRequest request, ClaimsPrincipal user, IMediator mediator, IEventAdminService admin, CancellationToken ct)
        {
            var adminId = UserId(user);
            var profile = await mediator.Send(new GetUserByIdQuery(adminId), ct);
            var adminName = $"{profile.Name} {profile.Surname}".Trim();
            if (adminName.Length == 0) adminName = user.FindFirstValue(ClaimTypes.Name) ?? adminId;

            var result = await admin.CreateAsync(request, adminId, adminName, ct);
            return Results.Created($"/api/events/admin/{result.Id}", result);
        }

        private static async Task<IResult> AdminUpdate(
            long id, SaveEventRequest request, IEventAdminService admin, CancellationToken ct)
            => Results.Ok(await admin.UpdateAsync(id, request, ct));

        private static async Task<IResult> AdminCancel(
            long id, CancelEventRequest request, IEventAdminService admin, CancellationToken ct)
            => Results.Ok(await admin.CancelAsync(id, request.Reason, ct));

        private static async Task<IResult> AdminUploadImage(
            long id, IFormFile image, IEventAdminService admin, IWebHostEnvironment env, CancellationToken ct)
        {
            var newUrl = await EventImageStorage.SaveAsync(image, env);
            if (newUrl == null)
                return Results.BadRequest(new
                {
                    error = "Yalnız jpg, jpeg, png və ya webp formatlı, 5MB-dan kiçik şəkillər yükləyə bilərsiniz."
                });

            string? oldUrl;
            try
            {
                oldUrl = await admin.GetImageUrlAsync(id, ct);
                await admin.SetImageAsync(id, newUrl, ct);
            }
            catch
            {
                EventImageStorage.DeleteIfExists(newUrl, env);
                throw;
            }

            EventImageStorage.DeleteIfExists(oldUrl, env);
            return Results.Ok(new { imageUrl = newUrl });
        }

        private static async Task<IResult> AdminDeleteImage(
            long id, IEventAdminService admin, IWebHostEnvironment env, CancellationToken ct)
        {
            var oldUrl = await admin.GetImageUrlAsync(id, ct);
            await admin.SetImageAsync(id, null, ct);
            EventImageStorage.DeleteIfExists(oldUrl, env);
            return Results.NoContent();
        }

        private static async Task<IResult> AdminCheckIn(
            long id, CheckInRequest request, ClaimsPrincipal user, IMediator mediator, IEventAdminService admin, CancellationToken ct)
        {
            var adminId = UserId(user);
            var profile = await mediator.Send(new GetUserByIdQuery(adminId), ct);
            var adminName = $"{profile.Name} {profile.Surname}".Trim();
            if (adminName.Length == 0) adminName = user.FindFirstValue(ClaimTypes.Name) ?? adminId;

            return Results.Ok(await admin.CheckInAsync(id, request, adminName, ct));
        }

        private static async Task<IResult> AdminUndoCheckIn(
            long id, long ticketId, IEventAdminService admin, CancellationToken ct)
            => Results.Ok(await admin.UndoCheckInAsync(id, ticketId, ct));
    }
}
