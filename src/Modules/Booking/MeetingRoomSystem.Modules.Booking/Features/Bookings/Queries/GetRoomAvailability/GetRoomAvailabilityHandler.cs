using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetRoomById;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRoomAvailability
{
    public class GetRoomAvailabilityHandler : IRequestHandler<GetRoomAvailabilityQuery, RoomAvailabilityResponse>
    {
        private readonly IBookingsDbContext _context;
        private readonly IMediator _mediator;

        public GetRoomAvailabilityHandler(IBookingsDbContext context, IMediator mediator)
        {
            _context = context;
            _mediator = mediator;
        }

        public async Task<RoomAvailabilityResponse> Handle(
            GetRoomAvailabilityQuery request, CancellationToken cancellationToken)
        {
            await _mediator.Send(new GetRoomByIdQuery(request.RoomId), cancellationToken);

            var rows = await _context.Bookings
                .Where(b => b.RoomId == request.RoomId
                         && (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.AwaitingPayment)
                         && b.StartTime < request.To
                         && b.EndTime > request.From)
                .OrderBy(b => b.StartTime)
                .Select(b => new { b.StartTime, b.EndTime })
                .ToListAsync(cancellationToken);

            var slots = rows.Select(r => new BusySlot(r.StartTime, r.EndTime)).ToList();

            return new RoomAvailabilityResponse(request.RoomId, request.From, request.To, slots);
        }
    }
}