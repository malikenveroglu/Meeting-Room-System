using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRevenueTrend;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetCancellationTrend
{
    public class GetCancellationTrendHandler : IRequestHandler<GetCancellationTrendQuery, List<CancellationPoint>>
    {
        private readonly IBookingsDbContext _context;

        public GetCancellationTrendHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<List<CancellationPoint>> Handle(GetCancellationTrendQuery request, CancellationToken cancellationToken)
        {
            var query = _context.Bookings.ExcludeEventHalls(_context)
                .Where(b => b.Status == BookingStatus.Cancelled)
                .AsQueryable();

            if (request.From.HasValue)
                query = query.Where(b => b.StartTime >= request.From.Value);

            if (request.To.HasValue)
                query = query.Where(b => b.StartTime <= request.To.Value);

            var startTimes = await query
                .Select(b => b.StartTime)
                .ToListAsync(cancellationToken);

            return startTimes
                .GroupBy(startTime => GetPeriodStart(startTime, request.GroupBy))
                .OrderBy(g => g.Key)
                .Select(g => new CancellationPoint(g.Key, g.Count()))
                .ToList();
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