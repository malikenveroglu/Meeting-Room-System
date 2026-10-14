using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Shared.Models;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetMyBookings
{
    public class GetMyBookingsHandler : IRequestHandler<GetMyBookingsQuery, PagedResult<BookingResponse>>
    {
        private readonly IBookingsDbContext _context;

        public GetMyBookingsHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<BookingResponse>> Handle(GetMyBookingsQuery request, CancellationToken cancellationToken)
        {
            var query = _context.Bookings.Where(b => b.OrganiserId == request.CurrentUserId);

            if (request.Status.HasValue)
                query = query.Where(b => b.Status == request.Status.Value);

            if (request.UpcomingOnly)
            {
                var bakuNow = BakuClock.Now;
                query = query.Where(b => b.EndTime >= bakuNow);
            }

            query = query.OrderByDescending(b => b.StartTime).ThenByDescending(b => b.Id);

            var page = request.Page < 1 ? 1 : request.Page;
            var pageSize = request.PageSize < 1 ? 10 : Math.Min(request.PageSize, 100);

            var totalCount = await query.CountAsync(cancellationToken);

            var bookings = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            var items = bookings.Select(b => new BookingResponse(
                b.Id, b.RoomId, b.RoomName, b.OrganiserId, b.OrganiserName,
                b.Title, b.StartTime, b.EndTime, b.Participants, b.Status,
                b.Type, b.TotalPrice, b.RejectionReason, Note: b.Note, PaymentStatus: b.PaymentStatus, PaymentDueAt: b.PaymentDueAt))
                .ToList();

            return new PagedResult<BookingResponse>(items, page, pageSize, totalCount);
        }
    }
}