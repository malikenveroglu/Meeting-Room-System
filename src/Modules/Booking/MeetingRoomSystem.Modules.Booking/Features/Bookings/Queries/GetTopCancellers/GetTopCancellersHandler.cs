using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetTopCancellers
{
    public class GetTopCancellersHandler : IRequestHandler<GetTopCancellersQuery, List<CancellerItem>>
    {
        private readonly IBookingsDbContext _context;

        public GetTopCancellersHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<List<CancellerItem>> Handle(GetTopCancellersQuery request, CancellationToken cancellationToken)
        {
            var query = _context.Bookings.ExcludeEventHalls(_context)
                .Where(b => b.Status == BookingStatus.Cancelled)
                .AsQueryable();

            if (request.From.HasValue)
                query = query.Where(b => b.StartTime >= request.From.Value);

            if (request.To.HasValue)
                query = query.Where(b => b.StartTime <= request.To.Value);

            var bookings = await query
                .Select(b => new { b.OrganiserId, b.OrganiserName })
                .ToListAsync(cancellationToken);

            var top = request.Top < 1 ? 10 : request.Top;

            return bookings
                .GroupBy(b => new { b.OrganiserId, b.OrganiserName })
                .Select(g => new CancellerItem(g.Key.OrganiserId, g.Key.OrganiserName, g.Count()))
                .OrderByDescending(c => c.CancelledCount)
                .Take(top)
                .ToList();
        }
    }
}