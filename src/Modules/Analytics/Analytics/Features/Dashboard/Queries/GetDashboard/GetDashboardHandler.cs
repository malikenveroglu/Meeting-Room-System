using MediatR;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetBookingStats;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRevenueTrend;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRoomsPerformance;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetTopOrganisers;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetTopCancellers;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetCancellationTrend;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRoomCancellations;

namespace MeetingRoomSystem.Modules.Analytics.Features.Dashboard.Queries.GetDashboard
{
    public class GetDashboardHandler : IRequestHandler<GetDashboardQuery, DashboardResponse>
    {
        private readonly IMediator _mediator;

        public GetDashboardHandler(IMediator mediator)
        {
            _mediator = mediator;
        }

        public async Task<DashboardResponse> Handle(GetDashboardQuery request, CancellationToken cancellationToken)
        {
            var summary = await _mediator.Send(new GetBookingStatsQuery(request.From, request.To), cancellationToken);

            var revenueTrend = await _mediator.Send(
                new GetRevenueTrendQuery(request.From, request.To, request.GroupBy), cancellationToken);

            var topRooms = await _mediator.Send(
                new GetRoomsPerformanceQuery(request.From, request.To, request.TopRoomsCount), cancellationToken);

            var topOrganisers = await _mediator.Send(
                new GetTopOrganisersQuery(request.From, request.To, request.TopOrganisersCount), cancellationToken);

            var topCancellers = await _mediator.Send(
                new GetTopCancellersQuery(request.From, request.To, request.TopCancellersCount), cancellationToken);

            var cancellationTrend = await _mediator.Send(
                new GetCancellationTrendQuery(request.From, request.To, request.GroupBy), cancellationToken);

            var roomCancellations = await _mediator.Send(
                new GetRoomCancellationsQuery(request.From, request.To, request.TopRoomsCount), cancellationToken);

            return new DashboardResponse(
                summary, revenueTrend, topRooms, topOrganisers,
                topCancellers, cancellationTrend, roomCancellations);
        }
    }
}