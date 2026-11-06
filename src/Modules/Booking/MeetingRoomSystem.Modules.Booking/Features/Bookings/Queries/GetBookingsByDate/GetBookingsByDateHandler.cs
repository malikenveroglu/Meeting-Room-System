using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetBookingsByDate
{
    public class GetBookingsByDateHandler : IRequestHandler<GetBookingsByDateQuery, List<BookingResponse>>
    {
        private readonly IBookingsDbContext _context;

        public GetBookingsByDateHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<List<BookingResponse>> Handle(GetBookingsByDateQuery request, CancellationToken cancellationToken)
        {
            var dayStart = request.Date.Date;
            var dayEnd = dayStart.AddDays(1);

            var bookings = await _context.Bookings.ExcludeEventHalls(_context)
                .Where(b => b.StartTime < dayEnd && b.EndTime > dayStart)
                .OrderBy(b => b.RoomName)
                .ThenBy(b => b.StartTime)
                .ToListAsync(cancellationToken);

            return bookings.Select(b => new BookingResponse(
                b.Id, b.RoomId, b.RoomName, b.OrganiserId, b.OrganiserName,
                b.Title, b.StartTime, b.EndTime, b.Participants, b.Status,
                b.Type, b.TotalPrice, Note: b.Note, PaymentStatus: b.PaymentStatus, PaymentDueAt: b.PaymentDueAt)).ToList();
        }
    }
}