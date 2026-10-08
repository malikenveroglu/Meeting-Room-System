using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetRoomById;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.UpdateBooking
{
    public class UpdateBookingHandler : IRequestHandler<UpdateBookingCommand, BookingResponse>
    {
        private readonly IBookingsDbContext _context;
        private readonly IMediator _mediator;

        public UpdateBookingHandler(IBookingsDbContext context, IMediator mediator)
        {
            _context = context;
            _mediator = mediator;
        }

        public async Task<BookingResponse> Handle(UpdateBookingCommand request, CancellationToken cancellationToken)
        {
            var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken);

            if (booking == null)
                throw new NotFoundException("Bron tapılmadı.");

            if (booking.OrganiserId != request.CurrentUserId && !request.IsAdmin)
                throw new ForbiddenException("Yalnız təşkilatçı bronu dəyişə bilər.");

            if (booking.Status is BookingStatus.Cancelled or BookingStatus.Rejected)
                throw new ConflictException("Ləğv edilmiş və ya rədd edilmiş bron dəyişdirilə bilməz.");

            if (!request.IsAdmin && booking.Status != BookingStatus.Pending)
                throw new ForbiddenException(
                    "Təsdiqlənmiş bronu yalnız admin dəyişə bilər. Dəyişiklik üçün bronu ləğv edib yenisini yaradın.");

            var bakuNow = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku"));

            if (booking.EndTime < bakuNow)
                throw new ConflictException("Bitmiş bron dəyişdirilə bilməz.");

            var startChanged = (request.StartTime - booking.StartTime).Duration() >= TimeSpan.FromMinutes(1);
            if (startChanged && request.StartTime <= bakuNow)
                throw new ArgumentException("Başlanğıc vaxtı keçmişdə ola bilməz.");

            if (request.EndTime <= bakuNow)
                throw new ArgumentException("Bitmə vaxtı keçmişdə ola bilməz.");

            var endChanged = (request.EndTime - booking.EndTime).Duration() >= TimeSpan.FromMinutes(1);
            var scheduleChanged = startChanged || endChanged || request.Type != booking.Type;

            var totalPrice = booking.TotalPrice;
            if (scheduleChanged || request.Participants != null)
            {
                var room = await _mediator.Send(new GetRoomByIdQuery(booking.RoomId), cancellationToken);

                if (scheduleChanged)
                    BookingTypeRules.EnsureAllowed(room.Type, request.Type);

                if (request.Participants is { Count: > 0 } && request.Participants.Count > room.Capacity)
                    throw new ArgumentException(
                        $"İştirakçıların sayı otağın tutumunu ({room.Capacity}) aşa bilməz.");

                if (scheduleChanged)
                {
                    totalPrice = BookingPriceCalculator.Calculate(
                        request.Type, request.StartTime, request.EndTime, room.PricePerHour, room.PricePerMonth);
                }
            }

            await using var tx = await _context.BeginAsync(booking.RoomId, cancellationToken);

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
            booking.Type = request.Type;
            booking.TotalPrice = totalPrice;
            if (request.Participants != null)
                booking.Participants = request.Participants;
            booking.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            return new BookingResponse(
                booking.Id, booking.RoomId, booking.RoomName, booking.OrganiserId, booking.OrganiserName,
                booking.Title, booking.StartTime, booking.EndTime, booking.Participants, booking.Status,
                booking.Type, booking.TotalPrice);
        }
    }
}