using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetTopOrganisers
{
    public class GetTopOrganisersHandler : IRequestHandler<GetTopOrganisersQuery, List<OrganiserPerformanceItem>>
    {
        private readonly IBookingsDbContext _context;

        public GetTopOrganisersHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<List<OrganiserPerformanceItem>> Handle(GetTopOrganisersQuery request, CancellationToken cancellationToken)
        {
            var query = _context.Bookings
                .Where(b => b.Status == BookingStatus.Confirmed)
                .AsQueryable();

            if (request.From.HasValue)
                query = query.Where(b => b.StartTime >= request.From.Value);

            if (request.To.HasValue)
                query = query.Where(b => b.StartTime <= request.To.Value);

            var bookings = await query
                .Select(b => new { b.OrganiserId, b.OrganiserName, b.TotalPrice })
                .ToListAsync(cancellationToken);

            var top = request.Top < 1 ? 10 : request.Top;

            return bookings
                .GroupBy(b => new { b.OrganiserId, b.OrganiserName })
                .Select(g => new OrganiserPerformanceItem(g.Key.OrganiserId, g.Key.OrganiserName, g.Count(), g.Sum(x => x.TotalPrice)))
                .OrderByDescending(o => o.TotalSpent)
                .Take(top)
                .ToList();
        }
    }
}