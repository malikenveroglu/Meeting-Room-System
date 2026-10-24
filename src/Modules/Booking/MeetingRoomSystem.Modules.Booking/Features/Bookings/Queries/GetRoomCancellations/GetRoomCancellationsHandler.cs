using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRoomCancellations
{
    public class GetRoomCancellationsHandler : IRequestHandler<GetRoomCancellationsQuery, List<RoomCancellationItem>>
    {
        private readonly IBookingsDbContext _context;

        public GetRoomCancellationsHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<List<RoomCancellationItem>> Handle(GetRoomCancellationsQuery request, CancellationToken cancellationToken)
        {
            var query = _context.Bookings.ExcludeEventHalls(_context)
                .Where(b => b.Status == BookingStatus.Cancelled)
                .AsQueryable();

            if (request.From.HasValue)
                query = query.Where(b => b.StartTime >= request.From.Value);

            if (request.To.HasValue)
                query = query.Where(b => b.StartTime <= request.To.Value);

            var bookings = await query
                .Select(b => new { b.RoomId, b.RoomName })
                .ToListAsync(cancellationToken);

            var top = request.Top < 1 ? 10 : request.Top;

            return bookings
                .GroupBy(b => new { b.RoomId, b.RoomName })
                .Select(g => new RoomCancellationItem(g.Key.RoomId, g.Key.RoomName, g.Count()))
                .OrderByDescending(r => r.CancelledCount)
                .Take(top)
                .ToList();
        }
    }
}