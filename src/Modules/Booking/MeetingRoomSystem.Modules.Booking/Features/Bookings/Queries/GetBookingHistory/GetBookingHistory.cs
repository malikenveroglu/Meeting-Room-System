using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetBookingHistory
{
    public record BookingHistoryResponse(
        DateTime At,
        BookingActorType ActorType,
        string? ActorName,
        string Action,
        string? Details);

    public record GetBookingHistoryQuery(long BookingId, string CurrentUserId, bool IsAdmin)
        : IRequest<List<BookingHistoryResponse>>;

    public class GetBookingHistoryHandler : IRequestHandler<GetBookingHistoryQuery, List<BookingHistoryResponse>>
    {
        private readonly IBookingsDbContext _context;

        public GetBookingHistoryHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<List<BookingHistoryResponse>> Handle(GetBookingHistoryQuery request, CancellationToken cancellationToken)
        {
            var organiserId = await _context.Bookings
                .Where(b => b.Id == request.BookingId)
                .Select(b => b.OrganiserId)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException("Bron tapılmadı.");

            if (organiserId != request.CurrentUserId && !request.IsAdmin)
                throw new ForbiddenException("Bu bronun tarixçəsini görməyə icazəniz yoxdur.");

            var rows = await _context.BookingHistories
                .AsNoTracking()
                .Where(h => h.BookingId == request.BookingId)
                .OrderBy(h => h.At)
                .ThenBy(h => h.Id)
                .ToListAsync(cancellationToken);

            return rows
                .Select(h => new BookingHistoryResponse(
                    h.At, h.ActorType, request.IsAdmin ? h.ActorName : null, h.Action, h.Details))
                .ToList();
        }
    }
}
