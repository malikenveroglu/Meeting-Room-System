using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Shared.Models;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetAllBookings
{
    public class GetAllBookingsHandler : IRequestHandler<GetAllBookingsQuery, PagedResult<BookingResponse>>
    {
        private readonly IBookingsDbContext _context;

        public GetAllBookingsHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<BookingResponse>> Handle(GetAllBookingsQuery request, CancellationToken cancellationToken)
        {
            var query = _context.Bookings.ExcludeEventHalls(_context).AsQueryable();

            if (request.Status.HasValue)
                query = query.Where(b => b.Status == request.Status.Value);

            if (request.DateFrom.HasValue)
                query = query.Where(b => b.EndTime >= request.DateFrom.Value);

            if (request.DateTo.HasValue)
                query = query.Where(b => b.StartTime <= request.DateTo.Value);

            if (request.RoomId.HasValue)
                query = query.Where(b => b.RoomId == request.RoomId.Value);

            if (!string.IsNullOrWhiteSpace(request.OrganiserId))
                query = query.Where(b => b.OrganiserId == request.OrganiserId);

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var term = request.Search.Trim();
                query = query.Where(b => b.Title.Contains(term) || (b.Code != null && b.Code.Contains(term)));
            }

            if (request.HasChangeRequest == true)
                query = query.Where(b => b.ChangeStatus != null && b.Status == Entities.BookingStatus.Confirmed);

            var ordered = request.SortAscending
                ? query.OrderBy(b => b.StartTime)
                : query.OrderByDescending(b => b.StartTime);

            query = request.SortAscending
                ? ordered.ThenBy(b => b.Id)
                : ordered.ThenByDescending(b => b.Id);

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
                PendingChange: BookingChangeDto.From(b), Extension: BookingExtensionDto.From(b), LastChange: BookingLastChangeDto.From(b), Code: b.Code)).ToList();

            return new PagedResult<BookingResponse>(items, page, pageSize, totalCount);
        }
    }
}