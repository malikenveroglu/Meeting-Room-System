using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MeetingRoomSystem.Modules.Booking.Services.Payments;

namespace MeetingRoomSystem.Modules.Booking.Endpoints
{
    public static class PaymentEndpoints
    {
        public record DemoCompleteRequest(bool Success);

        public static void MapPaymentEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/payments").WithTags("Payments");

            group.MapPost("/start/{bookingId:long}", StartPayment).RequireAuthorization();
            group.MapPost("/{paymentId:long}/demo-complete", CompleteDemo).RequireAuthorization();
        }

        private static async Task<IResult> StartPayment(
            long bookingId, ClaimsPrincipal user, IPaymentService payments, CancellationToken ct)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await payments.StartAsync(bookingId, userId, user.IsInRole("Admin"), ct);
            return Results.Ok(result);
        }

        private static async Task<IResult> CompleteDemo(
            long paymentId, DemoCompleteRequest request, ClaimsPrincipal user, IPaymentService payments, CancellationToken ct)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await payments.CompleteDemoAsync(paymentId, request.Success, userId, user.IsInRole("Admin"), ct);
            return Results.Ok(result);
        }
    }
}
