using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.UpdateBooking
{
    public class UpdateBookingHandler : IRequestHandler<UpdateBookingCommand, BookingResponse>
    {
        private readonly IBookingsDbContext _context;

        public UpdateBookingHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<BookingResponse> Handle(UpdateBookingCommand request, CancellationToken cancellationToken)
        {
            var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken);
            if (booking == null)
                throw new NotFoundException("Bron tapılmadı.");

            if (booking.OrganiserId != request.CurrentUserId && !request.IsAdmin)
                throw new ForbiddenException("Yalnız təşkilatçı bronu dəyişə bilər.");

            if (booking.Status == BookingStatus.Cancelled)
                throw new ConflictException("Ləğv edilmiş bron dəyişdirilə bilməz.");

            var hasOverlap = await _context.Bookings.AnyAsync(b =>
                b.Id != request.Id &&
                b.RoomId == booking.RoomId &&
                b.Status == BookingStatus.Confirmed &&
                b.StartTime < request.EndTime &&
                b.EndTime > request.StartTime,
                cancellationToken);

            if (hasOverlap)
                throw new ConflictException("Bu otaq seçilmiş vaxt aralığında artıq bron edilib.");

            booking.Title = request.Title;
            booking.StartTime = request.StartTime;
            booking.EndTime = request.EndTime;
            if (request.Participants != null)
                booking.Participants = request.Participants;
            booking.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return new BookingResponse(
                booking.Id, booking.RoomId, booking.RoomName, booking.OrganiserId, booking.OrganiserName,
                booking.Title, booking.StartTime, booking.EndTime, booking.Participants, booking.Status);
        }
    }
}