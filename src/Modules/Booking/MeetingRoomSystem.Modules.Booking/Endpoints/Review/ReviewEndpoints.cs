using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System.Security.Claims;
using MeetingRoomSystem.Modules.Booking.Features.Reviews;

namespace MeetingRoomSystem.Modules.Booking.Endpoints
{
    public record CreateReviewRequest(long BookingId, int Rating, string? Comment);

    public static class ReviewEndpoints
    {
        public static void MapReviewEndpoints(this WebApplication app)
        {
            var pub = app.MapGroup("/api/public/reviews")
                .WithTags("Public Reviews")
                .AllowAnonymous();

            pub.MapGet("/ratings", GetRatings);
            pub.MapGet("/top", GetTop);
            pub.MapGet("/rooms/{roomId:long}", GetRoomReviews);

            var group = app.MapGroup("/api/reviews").WithTags("Reviews");

            group.MapPost("/", CreateReview).RequireAuthorization();
            group.MapGet("/eligibility", GetEligibility).RequireAuthorization();

            group.MapGet("/", GetAdminReviews).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapPut("/{id:long}/hidden", SetHidden).RequireAuthorization(p => p.RequireRole("Admin"));
        }

        private static async Task<IResult> GetRatings(IMediator mediator, long[]? roomIds)
        {
            var result = await mediator.Send(new GetRoomRatingsQuery(roomIds?.ToList()));
            return Results.Ok(result);
        }

        private static async Task<IResult> GetTop(IMediator mediator, int take = 8, int minReviews = 1)
        {
            var result = await mediator.Send(new GetRoomRatingsQuery(null, Math.Clamp(take, 1, 20), minReviews));
            return Results.Ok(result);
        }

        private static async Task<IResult> GetRoomReviews(long roomId, IMediator mediator, int page = 1, int pageSize = 10)
        {
            var result = await mediator.Send(new GetRoomReviewsQuery(roomId, page, pageSize));
            return Results.Ok(result);
        }

        private static async Task<IResult> CreateReview(CreateReviewRequest request, ClaimsPrincipal user, IMediator mediator)
        {
            var currentUserId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await mediator.Send(new CreateReviewCommand(
                request.BookingId, request.Rating, request.Comment, currentUserId));
            return Results.Created($"/api/public/reviews/rooms/{result.RoomId}", result);
        }

        private static async Task<IResult> GetEligibility(long roomId, ClaimsPrincipal user, IMediator mediator)
        {
            var currentUserId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await mediator.Send(new GetReviewEligibilityQuery(roomId, currentUserId));
            return Results.Ok(result);
        }

        private static async Task<IResult> GetAdminReviews(
            IMediator mediator, bool? hidden, int? rating, long? roomId, string? reviewer = null, string? text = null,
            int page = 1, int pageSize = 15)
        {
            var result = await mediator.Send(new GetAdminReviewsQuery(hidden, rating, roomId, page, pageSize, reviewer, text));
            return Results.Ok(result);
        }

        private static async Task<IResult> SetHidden(long id, bool hidden, IMediator mediator)
        {
            await mediator.Send(new SetReviewHiddenCommand(id, hidden));
            return Results.Ok(new { success = true });
        }
    }
}
