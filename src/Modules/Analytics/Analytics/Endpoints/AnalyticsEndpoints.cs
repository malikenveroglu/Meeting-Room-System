using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRevenueTrend;
using MeetingRoomSystem.Modules.Analytics.Features.Dashboard.Queries.GetDashboard;

namespace MeetingRoomSystem.Modules.Analytics.Endpoints
{
    public static class AnalyticsEndpoints
    {
        public static void MapAnalyticsEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/analytics").WithTags("Analytics");

            group.MapGet("/dashboard", GetDashboard)
                .RequireAuthorization(p => p.RequireRole("Admin"));
        }

        private static async Task<IResult> GetDashboard(
            IMediator mediator,
            DateTime? from,
            DateTime? to,
            RevenueGroupBy groupBy = RevenueGroupBy.Day,
            int topRoomsCount = 5,
            int topOrganisersCount = 5)
        {
            var result = await mediator.Send(new GetDashboardQuery(from, to, groupBy, topRoomsCount, topOrganisersCount));
            return Results.Ok(result);
        }
    }
}