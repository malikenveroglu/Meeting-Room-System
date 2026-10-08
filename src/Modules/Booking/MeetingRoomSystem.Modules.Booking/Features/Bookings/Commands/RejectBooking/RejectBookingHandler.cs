using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.RejectBooking
{
    public class RejectBookingHandler : IRequestHandler<RejectBookingCommand, BookingResponse>
    {
        private readonly IBookingsDbContext _context;

        public RejectBookingHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<BookingResponse> Handle(RejectBookingCommand request, CancellationToken cancellationToken)
        {
            var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken);
            if (booking == null)
                throw new NotFoundException("Bron tapılmadı.");

            if (booking.Status != BookingStatus.Pending)
                throw new ConflictException("Yalnız gözləyən sorğu rədd edilə bilər.");

            booking.Status = BookingStatus.Rejected;
            booking.RejectionReason = request.Reason.Trim();
            booking.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return new BookingResponse(
                booking.Id, booking.RoomId, booking.RoomName, booking.OrganiserId, booking.OrganiserName,
                booking.Title, booking.StartTime, booking.EndTime, booking.Participants, booking.Status,
                booking.Type, booking.TotalPrice, booking.RejectionReason);
        }
    }
}