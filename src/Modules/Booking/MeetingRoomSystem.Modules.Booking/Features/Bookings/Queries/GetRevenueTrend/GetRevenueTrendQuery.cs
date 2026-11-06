using MediatR;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRevenueTrend
{
    public enum RevenueGroupBy
    {
        Day = 1,
        Week = 2,
        Month = 3
    }

    public record GetRevenueTrendQuery(
        DateTime? From = null,
        DateTime? To = null,
        RevenueGroupBy GroupBy = RevenueGroupBy.Day) : IRequest<GetRevenueTrendResponse>;

    public record RevenuePoint(DateTime PeriodStart, int BookingCount, decimal Revenue);

    public record GetRevenueTrendResponse(List<RevenuePoint> Points, decimal TotalRevenue);
}