using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRoomsPerformance
{
    public class GetRoomsPerformanceHandler : IRequestHandler<GetRoomsPerformanceQuery, List<RoomPerformanceItem>>
    {
        private readonly IBookingsDbContext _context;

        public GetRoomsPerformanceHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<List<RoomPerformanceItem>> Handle(GetRoomsPerformanceQuery request, CancellationToken cancellationToken)
        {
            var query = _context.Bookings
                .Where(b => b.Status == BookingStatus.Confirmed)
                .AsQueryable();

            if (request.From.HasValue)
                query = query.Where(b => b.StartTime >= request.From.Value);

            if (request.To.HasValue)
                query = query.Where(b => b.StartTime <= request.To.Value);

            var bookings = await query
                .Select(b => new { b.RoomId, b.RoomName, b.TotalPrice })
                .ToListAsync(cancellationToken);

            var top = request.Top < 1 ? 10 : request.Top;

            return bookings
                .GroupBy(b => new { b.RoomId, b.RoomName })
                .Select(g => new RoomPerformanceItem(g.Key.RoomId, g.Key.RoomName, g.Count(), g.Sum(x => x.TotalPrice)))
                .OrderByDescending(r => r.TotalRevenue)
                .Take(top)
                .ToList();
        }
    }
}