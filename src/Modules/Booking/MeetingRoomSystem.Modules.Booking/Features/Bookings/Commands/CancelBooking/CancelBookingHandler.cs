using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Services;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CancelBooking
{
    public class CancelBookingHandler : IRequestHandler<CancelBookingCommand, CancelBookingResponse>
    {
        private readonly IBookingsDbContext _context;
        private readonly IBookingNotifier _notifier;

        public CancelBookingHandler(IBookingsDbContext context, IBookingNotifier notifier)
        {
            _context = context;
            _notifier = notifier;
        }

        public async Task<CancelBookingResponse> Handle(CancelBookingCommand request, CancellationToken cancellationToken)
        {
            var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken);
            if (booking == null)
                throw new NotFoundException("Bron tapılmadı.");

            if (booking.OrganiserId != request.CurrentUserId && !request.IsAdmin)
                throw new ForbiddenException("Yalnız təşkilatçı bronu ləğv edə bilər.");

            if (booking.Status == BookingStatus.Cancelled)
                throw new ConflictException("Bron artıq ləğv edilib.");

            if (booking.Status == BookingStatus.Rejected)
                throw new ConflictException("Rədd edilmiş sorğu ləğv edilə bilməz.");

            var bakuNow = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku"));

            if (booking.EndTime < bakuNow)
                throw new ConflictException("Bitmiş bron ləğv edilə bilməz.");

            if (!request.IsAdmin && booking.Status == BookingStatus.Confirmed && booking.StartTime <= bakuNow)
                throw new ForbiddenException("Başlamış bronu yalnız admin ləğv edə bilər.");

            booking.Status = BookingStatus.Cancelled;
            booking.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            await _notifier.CancelledAsync(booking, request.IsAdmin);

            return new CancelBookingResponse(true);
        }
    }
}