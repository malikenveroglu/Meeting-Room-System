using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetAllRooms;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetBookingStats
{
    public class GetBookingStatsHandler : IRequestHandler<GetBookingStatsQuery, BookingStatsResponse>
    {
        private readonly IBookingsDbContext _context;
        private readonly IMediator _mediator;

        public GetBookingStatsHandler(IBookingsDbContext context, IMediator mediator)
        {
            _context = context;
            _mediator = mediator;
        }

        public async Task<BookingStatsResponse> Handle(GetBookingStatsQuery request, CancellationToken cancellationToken)
        {
            var query = _context.Bookings.AsQueryable();

            if (request.From.HasValue)
                query = query.Where(b => b.StartTime >= request.From.Value);

            if (request.To.HasValue)
                query = query.Where(b => b.StartTime <= request.To.Value);

            var bookings = await query
                .Select(b => new
                {
                    b.RoomId,
                    b.RoomName,
                    b.OrganiserId,
                    b.OrganiserName,
                    b.StartTime,
                    b.EndTime,
                    b.Status,
                    b.TotalPrice,
                    ParticipantsCount = b.Participants.Count
                })
                .ToListAsync(cancellationToken);

            var bakuZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku");
            var nowBaku = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, bakuZone);
            var todayBaku = nowBaku.Date;
            var tomorrowBaku = todayBaku.AddDays(1);
            var totalBookings = bookings.Count;
            var confirmed = bookings.Where(b => b.Status == BookingStatus.Confirmed).ToList();
            var confirmedCount = confirmed.Count;
            var cancelledCount = totalBookings - confirmedCount;
            var cancellationRate = totalBookings == 0 ? 0 : Math.Round(cancelledCount * 100.0 / totalBookings, 1);
            var todayCount = bookings.Count(b => b.StartTime.Date == todayBaku);
            var upcomingCount = confirmed.Count(b => b.StartTime.Date >= tomorrowBaku);
            var totalParticipants = confirmed.Sum(b => b.ParticipantsCount);

            //var today = DateTime.UtcNow.Date;
            //var now = DateTime.UtcNow;
            //var totalBookings = bookings.Count;
            //var confirmed = bookings.Where(b => b.Status == BookingStatus.Confirmed).ToList();
            //var confirmedCount = confirmed.Count;
            //var cancelledCount = totalBookings - confirmedCount;
            //var cancellationRate = totalBookings == 0 ? 0 : Math.Round(cancelledCount * 100.0 / totalBookings, 1);
            //var todayCount = bookings.Count(b => b.StartTime.Date == today);
            //var upcomingCount = confirmed.Count(b => b.EndTime >= now);
            //var totalParticipants = confirmed.Sum(b => b.ParticipantsCount);

            var totalRevenue = confirmed.Sum(b => b.TotalPrice);
            var averageBookingPrice = confirmedCount == 0 ? 0 : Math.Round(totalRevenue / confirmedCount, 2);

            RoomStat? mostBookedRoom = null;
            if (bookings.Count > 0)
            {
                var group = bookings
                    .GroupBy(b => new { b.RoomId, b.RoomName })
                    .OrderByDescending(g => g.Count())
                    .First();
                mostBookedRoom = new RoomStat(group.Key.RoomName, group.Count());
            }

            OrganiserStat? topOrganiser = null;
            if (bookings.Count > 0)
            {
                var group = bookings
                    .GroupBy(b => new { b.OrganiserId, b.OrganiserName })
                    .OrderByDescending(g => g.Count())
                    .First();
                topOrganiser = new OrganiserStat(group.Key.OrganiserName, group.Count());
            }

            FloorStat? busiestFloor = null;
            if (bookings.Count > 0)
            {
                var roomsResult = await _mediator.Send(new GetAllRoomsQuery(PageSize: 100), cancellationToken);
                var floorByRoomId = roomsResult.Items.ToDictionary(r => r.Id, r => r.FloorName);

                var floorGroup = bookings
                    .Where(b => floorByRoomId.ContainsKey(b.RoomId))
                    .GroupBy(b => floorByRoomId[b.RoomId])
                    .OrderByDescending(g => g.Count())
                    .FirstOrDefault();

                if (floorGroup != null)
                    busiestFloor = new FloorStat(floorGroup.Key, floorGroup.Count());
            }

            return new BookingStatsResponse(
                totalBookings, confirmedCount, cancelledCount, cancellationRate,
                todayCount, upcomingCount, totalParticipants,
                totalRevenue, averageBookingPrice,
                mostBookedRoom, busiestFloor, topOrganiser);
        }
    }
}