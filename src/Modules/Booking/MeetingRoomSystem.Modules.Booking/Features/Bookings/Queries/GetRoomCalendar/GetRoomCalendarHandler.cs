using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetRoomById;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRoomCalendar
{
    public class GetRoomCalendarHandler : IRequestHandler<GetRoomCalendarQuery, List<BookingResponse>>
    {
        private readonly IBookingsDbContext _context;
        private readonly IMediator _mediator;

        public GetRoomCalendarHandler(IBookingsDbContext context, IMediator mediator)
        {
            _context = context;
            _mediator = mediator;
        }

        public async Task<List<BookingResponse>> Handle(GetRoomCalendarQuery request, CancellationToken cancellationToken)
        {
            await _mediator.Send(new GetRoomByIdQuery(request.RoomId), cancellationToken);

            var bookings = await _context.Bookings
                .Where(b => b.RoomId == request.RoomId
                         && b.StartTime < request.To
                         && b.EndTime > request.From)
                .OrderBy(b => b.StartTime)
                .ToListAsync(cancellationToken);

            return bookings.Select(b => new BookingResponse(
            b.Id, b.RoomId, b.RoomName, b.OrganiserId, b.OrganiserName,
            b.Title, b.StartTime, b.EndTime, b.Participants, b.Status,
            b.Type, b.TotalPrice, Note: b.Note, PaymentStatus: b.PaymentStatus, PaymentDueAt: b.PaymentDueAt))
            .ToList();
        }
    }
}