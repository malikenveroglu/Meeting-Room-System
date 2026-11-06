using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetBookingById
{
    public class GetBookingByIdHandler : IRequestHandler<GetBookingByIdQuery, BookingResponse>
    {
        private readonly IBookingsDbContext _context;

        public GetBookingByIdHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<BookingResponse> Handle(GetBookingByIdQuery request, CancellationToken cancellationToken)
        {
            var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken);
            if (booking == null)
                throw new NotFoundException("Bron tapılmadı.");

            if (booking.OrganiserId != request.CurrentUserId && !request.IsAdmin)
                throw new ForbiddenException("Bu bronu görməyə icazəniz yoxdur.");

            return new BookingResponse(
                booking.Id, booking.RoomId, booking.RoomName, booking.OrganiserId, booking.OrganiserName,
                booking.Title, booking.StartTime, booking.EndTime, booking.Participants, booking.Status,
                booking.Type, booking.TotalPrice, booking.RejectionReason, booking.CreatedAt, booking.Note,
                booking.PaymentStatus, booking.PaymentDueAt, booking.FrozenAt, booking.FrozenRemainingDays, booking.FreezeCount,
                BookingChangeDto.From(booking), BookingExtensionDto.From(booking), BookingLastChangeDto.From(booking), Code: booking.Code);
        }
    }
}