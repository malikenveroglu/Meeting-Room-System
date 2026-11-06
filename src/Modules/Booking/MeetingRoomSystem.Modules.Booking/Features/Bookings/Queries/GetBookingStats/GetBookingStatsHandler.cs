using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Services.Payments;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetAllRooms;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetBookingStats
{
    public class GetBookingStatsHandler : IRequestHandler<GetBookingStatsQuery, BookingStatsResponse>
    {
        private readonly IBookingsDbContext _context;
        private readonly IMediator _mediator;
        private readonly IPaymentService _payments;

        public GetBookingStatsHandler(IBookingsDbContext context, IMediator mediator, IPaymentService payments)
        {
            _context = context;
            _mediator = mediator;
            _payments = payments;
        }

        public async Task<BookingStatsResponse> Handle(GetBookingStatsQuery request, CancellationToken cancellationToken)
        {
            var query = _context.Bookings.ExcludeEventHalls(_context).AsQueryable();

            if (request.From.HasValue)
                query = query.Where(b => b.StartTime >= request.From.Value);

            if (request.To.HasValue)
                query = query.Where(b => b.StartTime <= request.To.Value);

            var bookings = await query
                .Select(b => new
                {
                    b.Id,
                    b.RoomId,
                    b.RoomName,
                    b.OrganiserId,
                    b.OrganiserName,
                    b.StartTime,
                    b.EndTime,
                    b.Status,
                    b.TotalPrice,
                    b.PaymentStatus,
                    ParticipantsCount = b.Participants.Count
                })
                .ToListAsync(cancellationToken);

            var bakuZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku");
            var nowBaku = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, bakuZone);
            var todayBaku = nowBaku.Date;
            var tomorrowBaku = todayBaku.AddDays(1);
            var totalBookings = bookings.Count(b => b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Cancelled);
            var confirmed = bookings.Where(b => b.Status == BookingStatus.Confirmed).ToList();
            var confirmedCount = confirmed.Count;
            var cancelledCount = bookings.Count(b => b.Status == BookingStatus.Cancelled);
            var cancellationRate = totalBookings == 0 ? 0 : Math.Round(cancelledCount * 100.0 / totalBookings, 1);
            var todayCount = confirmed.Count(b => b.StartTime.Date == todayBaku);
            var upcomingCount = confirmed.Count(b => b.StartTime.Date >= tomorrowBaku);
            var totalParticipants = confirmed.Sum(b => b.ParticipantsCount);

            var forfeited = bookings
                .Where(b => b.Status == BookingStatus.Cancelled && b.PaymentStatus == BookingPaymentStatus.Forfeited)
                .ToList();
            var revenueCount = confirmedCount + forfeited.Count;
            var totalRevenue = confirmed.Sum(b => b.TotalPrice) + forfeited.Sum(b => b.TotalPrice);
            var averageBookingPrice = revenueCount == 0 ? 0 : Math.Round(totalRevenue / revenueCount, 2);

            var awaiting = bookings.Where(b => b.Status == BookingStatus.AwaitingPayment).ToList();

            var bookingIds = bookings.Select(b => b.Id).ToList();
            var refundedByBooking = bookingIds.Count == 0
                ? new Dictionary<long, decimal>()
                : await _context.Payments
                    .Where(p => bookingIds.Contains(p.BookingId) && p.RefundedAmount > 0)
                    .GroupBy(p => p.BookingId)
                    .Select(g => new { BookingId = g.Key, Amount = g.Sum(p => p.RefundedAmount ?? 0m) })
                    .ToDictionaryAsync(x => x.BookingId, x => x.Amount, cancellationToken);

            var refunded = bookings
                .Where(b => b.PaymentStatus == BookingPaymentStatus.Refunded || refundedByBooking.ContainsKey(b.Id))
                .ToList();
            var refundedAmount = refunded.Sum(b => refundedByBooking.TryGetValue(b.Id, out var amt) ? amt : b.TotalPrice);
            var refundPending = bookings.Where(b => b.PaymentStatus == BookingPaymentStatus.RefundPending).ToList();
            var paymentExpiredCount = bookings.Count(b => b.Status == BookingStatus.PaymentExpired);

            var changeQuery = _context.Bookings.ExcludeEventHalls(_context)
                .AsNoTracking()
                .Where(b => b.ChangeStatus == BookingChangeStatus.Requested
                        && b.Status == BookingStatus.Confirmed
                        && b.PaymentStatus == BookingPaymentStatus.Paid
                        && b.ChangePrice != null
                        && b.ChangePrice < b.TotalPrice);

            if (request.From.HasValue)
                changeQuery = changeQuery.Where(b => b.StartTime >= request.From.Value);

            if (request.To.HasValue)
                changeQuery = changeQuery.Where(b => b.StartTime <= request.To.Value);

            var pendingChangeRefunds = (await changeQuery.ToListAsync(cancellationToken))
                .Where(b => _payments.IsChangeDifferenceRefundable(b))
                .ToList();
            var pendingChangeRefundAmount = pendingChangeRefunds.Sum(b => b.TotalPrice - (b.ChangePrice ?? b.TotalPrice));

            RoomStat? mostBookedRoom = null;
            if (confirmed.Count > 0)
            {
                var group = confirmed
                    .GroupBy(b => new { b.RoomId, b.RoomName })
                    .OrderByDescending(g => g.Count())
                    .First();
                mostBookedRoom = new RoomStat(group.Key.RoomName, group.Count());
            }

            OrganiserStat? topOrganiser = null;
            if (confirmed.Count > 0)
            {
                var group = confirmed
                    .GroupBy(b => new { b.OrganiserId, b.OrganiserName })
                    .OrderByDescending(g => g.Count())
                    .First();
                topOrganiser = new OrganiserStat(group.Key.OrganiserName, group.Count());
            }

            FloorStat? busiestFloor = null;
            if (confirmed.Count > 0)
            {
                var roomsResult = await _mediator.Send(new GetAllRoomsQuery(PageSize: 1000), cancellationToken);
                var floorByRoomId = roomsResult.Items.ToDictionary(r => r.Id, r => r.FloorName);

                var floorGroup = confirmed
                    .Where(b => floorByRoomId.ContainsKey(b.RoomId))
                    .GroupBy(b => floorByRoomId[b.RoomId])
                    .OrderByDescending(g => g.Count())
                    .FirstOrDefault();

                if (floorGroup != null)
                    busiestFloor = new FloorStat(floorGroup.Key, floorGroup.Count());
            }

            var rejectedCount = bookings.Count(b => b.Status == BookingStatus.Rejected);
            var pendingCount = bookings.Count(b => b.Status == BookingStatus.Pending);

            return new BookingStatsResponse(
                totalBookings, confirmedCount, cancelledCount, cancellationRate,
                todayCount, upcomingCount, totalParticipants,
                totalRevenue, averageBookingPrice,
                mostBookedRoom, busiestFloor, topOrganiser, rejectedCount,
                paymentExpiredCount,
                awaiting.Count, awaiting.Sum(b => b.TotalPrice),
                refunded.Count, refundedAmount,
                refundPending.Count, refundPending.Sum(b => b.TotalPrice),
                forfeited.Count, forfeited.Sum(b => b.TotalPrice),
                pendingCount,
                pendingChangeRefunds.Count, pendingChangeRefundAmount);
        }
    }
}