using MediatR;
using Microsoft.Extensions.Logging;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Modules.Booking.Services;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.RejectBooking
{
    public class RejectBookingHandler : IRequestHandler<RejectBookingCommand, BookingResponse>
    {
        private readonly IBookingsDbContext _context;
        private readonly IBookingNotifier _notifier;
        private readonly ILogger<BusinessLog> _biz;

        public RejectBookingHandler(IBookingsDbContext context, IBookingNotifier notifier, ILogger<BusinessLog> biz)
        {
            _biz = biz;
            _context = context;
            _notifier = notifier;
        }

        public async Task<BookingResponse> Handle(RejectBookingCommand request, CancellationToken cancellationToken)
        {
            var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken);
            if (booking == null)
                throw new NotFoundException("Bron tapılmadı.");

            await _context.EnsureNotEventHallAsync(booking.Id, cancellationToken);

            if (booking.Status != BookingStatus.Pending)
                throw new ConflictException("Yalnız gözləyən sorğu rədd edilə bilər.");

            booking.Status = BookingStatus.Rejected;
            booking.RejectionReason = request.Reason.Trim();
            booking.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            _biz.LogInformation("Bron rədd edildi: {Code}, səbəb: {Reason}", booking.Code ?? booking.Id.ToString(), booking.RejectionReason);

            await _notifier.RejectedAsync(booking);

            return new BookingResponse(
                booking.Id, booking.RoomId, booking.RoomName, booking.OrganiserId, booking.OrganiserName,
                booking.Title, booking.StartTime, booking.EndTime, booking.Participants, booking.Status,
                booking.Type, booking.TotalPrice, booking.RejectionReason, Note: booking.Note, PaymentStatus: booking.PaymentStatus, PaymentDueAt: booking.PaymentDueAt);
        }
    }
}