using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MeetingRoomSystem.Modules.Booking.Services.Notifications;

namespace MeetingRoomSystem.Modules.Booking.Endpoints
{
    public static class NotificationEndpoints
    {
        public static void MapNotificationEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/notifications").WithTags("Notifications").RequireAuthorization();

            group.MapGet("/summary", async (ClaimsPrincipal user, INotificationService service, CancellationToken ct) =>
                Results.Ok(await service.GetSummaryAsync(UserId(user), user.IsInRole("Admin"), 6, ct)));

            group.MapGet("/", async (ClaimsPrincipal user, INotificationService service, CancellationToken ct,
                int page = 1, int pageSize = 15, bool unreadOnly = false) =>
                Results.Ok(await service.ListAsync(UserId(user), user.IsInRole("Admin"), page, pageSize, unreadOnly, ct)));

            group.MapPost("/{id:long}/read", async (long id, ClaimsPrincipal user, INotificationService service, CancellationToken ct) =>
            {
                await service.MarkReadAsync(id, UserId(user), user.IsInRole("Admin"), ct);
                return Results.NoContent();
            });

            group.MapPost("/read-all", async (ClaimsPrincipal user, INotificationService service, CancellationToken ct) =>
            {
                await service.MarkAllReadAsync(UserId(user), user.IsInRole("Admin"), ct);
                return Results.NoContent();
            });
        }

        private static string UserId(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier)!;
    }
}
