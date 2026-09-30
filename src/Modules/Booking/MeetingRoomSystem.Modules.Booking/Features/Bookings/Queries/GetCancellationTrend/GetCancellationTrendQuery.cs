using MediatR;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRevenueTrend;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetCancellationTrend
{
    public record GetCancellationTrendQuery(
        DateTime? From = null,
        DateTime? To = null,
        RevenueGroupBy GroupBy = RevenueGroupBy.Day) : IRequest<List<CancellationPoint>>;

    public record CancellationPoint(DateTime PeriodStart, int CancelledCount);
}