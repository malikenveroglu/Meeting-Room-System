using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CancelBooking
{
    public class CancelBookingHandler : IRequestHandler<CancelBookingCommand, CancelBookingResponse>
    {
        private readonly IBookingsDbContext _context;

        public CancelBookingHandler(IBookingsDbContext context)
        {
            _context = context;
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

            var bakuNow = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku"));

            if (booking.EndTime < bakuNow)
                throw new ConflictException("Bitmiş bron ləğv edilə bilməz.");

            booking.Status = BookingStatus.Cancelled;
            booking.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return new CancelBookingResponse(true);
        }
    }
}