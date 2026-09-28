using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRevenueTrend
{
    public class GetRevenueTrendHandler : IRequestHandler<GetRevenueTrendQuery, GetRevenueTrendResponse>
    {
        private readonly IBookingsDbContext _context;

        public GetRevenueTrendHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<GetRevenueTrendResponse> Handle(GetRevenueTrendQuery request, CancellationToken cancellationToken)
        {
            var query = _context.Bookings
                .Where(b => b.Status == BookingStatus.Confirmed)
                .AsQueryable();

            if (request.From.HasValue)
                query = query.Where(b => b.StartTime >= request.From.Value);

            if (request.To.HasValue)
                query = query.Where(b => b.StartTime <= request.To.Value);

            var bookings = await query
                .Select(b => new { b.StartTime, b.TotalPrice })
                .ToListAsync(cancellationToken);

            var points = bookings
                .GroupBy(b => GetPeriodStart(b.StartTime, request.GroupBy))
                .OrderBy(g => g.Key)
                .Select(g => new RevenuePoint(g.Key, g.Count(), g.Sum(x => x.TotalPrice)))
                .ToList();

            var totalRevenue = bookings.Sum(b => b.TotalPrice);

            return new GetRevenueTrendResponse(points, totalRevenue);
        }

        private static DateTime GetPeriodStart(DateTime startTime, RevenueGroupBy groupBy)
        {
            var date = startTime.Date;
            return groupBy switch
            {
                RevenueGroupBy.Week => date.AddDays(-(((int)date.DayOfWeek + 6) % 7)),
                RevenueGroupBy.Month => new DateTime(date.Year, date.Month, 1),
                _ => date, 
            };
        }
    }
}