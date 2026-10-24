using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetAllRooms;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetBookingEditOptions
{
    public class GetBookingEditOptionsHandler : IRequestHandler<GetBookingEditOptionsQuery, BookingEditOptionsResponse>
    {
        private readonly IBookingsDbContext _context;
        private readonly IMediator _mediator;

        public GetBookingEditOptionsHandler(IBookingsDbContext context, IMediator mediator)
        {
            _context = context;
            _mediator = mediator;
        }

        public async Task<BookingEditOptionsResponse> Handle(
            GetBookingEditOptionsQuery request, CancellationToken cancellationToken)
        {
            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.Id == request.BookingId, cancellationToken);

            if (booking == null)
                throw new NotFoundException("Bron tapılmadı.");

            await _context.EnsureNotEventHallAsync(booking.Id, cancellationToken);

            if (booking.OrganiserId != request.CurrentUserId && !request.IsAdmin)
                throw new ForbiddenException("Bu bronu görməyə icazəniz yoxdur.");

            if (booking.Status is BookingStatus.Cancelled or BookingStatus.Rejected or BookingStatus.PaymentExpired)
                throw new ConflictException("Ləğv edilmiş və ya rədd edilmiş bron dəyişdirilə bilməz.");

            var rooms = await _mediator.Send(new GetAllRoomsQuery(
                MinCapacity: request.ParticipantCount is > 0 ? request.ParticipantCount : null,
                SortBy: RoomSortBy.Name,
                Descending: false,
                Page: 1,
                PageSize: 1000), cancellationToken);

            var busyRoomIds = await _context.Bookings
                .Where(b => b.Id != booking.Id
                         && (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.AwaitingPayment)
                         && b.StartTime < request.EndTime
                         && b.EndTime > request.StartTime)
                .Select(b => b.RoomId)
                .Distinct()
                .ToListAsync(cancellationToken);

            var options = rooms.Items
                .Where(r => !busyRoomIds.Contains(r.Id))
                .Where(r => BookingTypeRules.IsAllowed(r.Type, request.Type))
                .Select(r =>
                {
                    var price = BookingPriceCalculator.Calculate(
                        request.Type, request.StartTime, request.EndTime, r.PricePerHour, r.PricePerMonth);

                    return new BookingEditRoomOption(
                        r.Id, r.Name, r.FloorName, r.Capacity, r.Type,
                        price, price - booking.TotalPrice, r.Id == booking.RoomId);
                })
                .OrderByDescending(o => o.IsCurrent)
                .ThenBy(o => o.RoomName)
                .ToList();

            return new BookingEditOptionsResponse(booking.Id, booking.RoomId, booking.TotalPrice, options);
        }
    }
}
