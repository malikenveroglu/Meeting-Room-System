using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetCustomerStats
{
    public class GetCustomerStatsHandler : IRequestHandler<GetCustomerStatsQuery, List<CustomerStatsItem>>
    {
        private const int MaxIds = 200;

        private readonly IBookingsDbContext _context;

        public GetCustomerStatsHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<List<CustomerStatsItem>> Handle(GetCustomerStatsQuery request, CancellationToken cancellationToken)
        {
            var ids = request.OrganiserIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct()
                .Take(MaxIds)
                .ToList();

            if (ids.Count == 0)
                return new List<CustomerStatsItem>();

            var bookings = await _context.Bookings.ExcludeEventHalls(_context)
                .Where(b => ids.Contains(b.OrganiserId))
                .Select(b => new { b.OrganiserId, b.Status, b.PaymentStatus, b.StartTime, b.TotalPrice })
                .ToListAsync(cancellationToken);

            var bakuZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku");
            var nowBaku = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, bakuZone);

            var lookup = bookings.ToLookup(b => b.OrganiserId);

            return ids.Select(id =>
            {
                var list = lookup[id].ToList();
                var confirmed = list.Where(b => b.Status == BookingStatus.Confirmed).ToList();

                var cancelled = list.Count(b => b.Status == BookingStatus.Cancelled);
                var rejected = list.Count(b => b.Status == BookingStatus.Rejected);

                var forfeited = list
                    .Where(b => b.Status == BookingStatus.Cancelled && b.PaymentStatus == BookingPaymentStatus.Forfeited)
                    .Sum(b => b.TotalPrice);

                return new CustomerStatsItem(
                    id,
                    confirmed.Count + cancelled,
                    confirmed.Count,
                    cancelled,
                    confirmed.Count(b => b.StartTime > nowBaku),
                    confirmed.Sum(b => b.TotalPrice) + forfeited,
                    rejected);
            }).ToList();
        }
    }
}