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
            var query = _context.Bookings.ExcludeEventHalls(_context).Where(b => b.OrganiserId == request.CurrentUserId);

            if (request.Status.HasValue)
                query = query.Where(b => b.Status == request.Status.Value);

            if (request.UpcomingOnly)
            {
                var bakuNow = BakuClock.Now;
                query = query.Where(b => b.EndTime >= bakuNow);
            }

            if (request.DateFrom.HasValue)
            {
                var fromDate = request.DateFrom.Value.Date;
                query = query.Where(b => b.EndTime >= fromDate);
            }

            if (request.DateTo.HasValue)
            {
                var toDate = request.DateTo.Value.Date.AddDays(1);
                query = query.Where(b => b.StartTime < toDate);
            }

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var term = request.Search.Trim();
                query = query.Where(b => b.Title.Contains(term) || b.RoomName.Contains(term) || (b.Code != null && b.Code.Contains(term)));
            }

            query = request.SortAscending
                ? query.OrderBy(b => b.StartTime).ThenBy(b => b.Id)
                : query.OrderByDescending(b => b.StartTime).ThenByDescending(b => b.Id);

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
                b.Type, b.TotalPrice, b.RejectionReason, Note: b.Note, PaymentStatus: b.PaymentStatus, PaymentDueAt: b.PaymentDueAt,
                FrozenAt: b.FrozenAt, FrozenRemainingDays: b.FrozenRemainingDays, FreezeCount: b.FreezeCount,
                PendingChange: BookingChangeDto.From(b), Extension: BookingExtensionDto.From(b), LastChange: BookingLastChangeDto.From(b), Code: b.Code))
                .ToList();

            return new PagedResult<BookingResponse>(items, page, pageSize, totalCount);
        }
    }
}