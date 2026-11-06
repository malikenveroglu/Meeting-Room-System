using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRoomAvailability;

namespace MeetingRoomSystem.Modules.Booking.Endpoints
{
    public static class AvailabilityEndpoints
    {
        public static void MapAvailabilityEndpoints(this WebApplication app)
        {
            app.MapGet("/api/rooms/{roomId:long}/availability", GetRoomAvailability)
                .WithTags("Availability")
                .RequireAuthorization();
        }

        private static async Task<IResult> GetRoomAvailability(
            long roomId, DateTime from, DateTime to, IMediator mediator)
        {
            var result = await mediator.Send(new GetRoomAvailabilityQuery(roomId, from, to));
            return Results.Ok(result);
        }
    }
}