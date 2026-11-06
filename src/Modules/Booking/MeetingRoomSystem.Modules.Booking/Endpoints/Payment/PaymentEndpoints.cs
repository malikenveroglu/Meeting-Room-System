using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Payments.Queries.GetMyPayments;
using MeetingRoomSystem.Modules.Booking.Services.Payments;

namespace MeetingRoomSystem.Modules.Booking.Endpoints
{
    public static class PaymentEndpoints
    {
        public record DemoCompleteRequest(bool Success);

        public static void MapPaymentEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/payments").WithTags("Payments");

            group.MapGet("/my", GetMyPayments).RequireAuthorization();
            group.MapPost("/start/{bookingId:long}", StartPayment).RequireAuthorization();
            group.MapPost("/{paymentId:long}/demo-complete", CompleteDemo).RequireAuthorization();
        }

        private static async Task<IResult> GetMyPayments(
            IMediator mediator, ClaimsPrincipal user,
            PaymentState? status = null, DateTime? dateFrom = null, DateTime? dateTo = null,
            int page = 1, int pageSize = 10)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await mediator.Send(new GetMyPaymentsQuery(userId, status, dateFrom, dateTo, page, pageSize));
            return Results.Ok(result);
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
