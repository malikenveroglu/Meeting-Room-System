using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Modules.Booking.Services;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetRoomById;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.UpdateBooking
{
    public class UpdateBookingHandler : IRequestHandler<UpdateBookingCommand, BookingResponse>
    {
        public const int CustomerEditCutoffHours = 1;

        private readonly IBookingsDbContext _context;
        private readonly IMediator _mediator;
        private readonly IBookingNotifier _notifier;

        public UpdateBookingHandler(IBookingsDbContext context, IMediator mediator, IBookingNotifier notifier)
        {
            _context = context;
            _mediator = mediator;
            _notifier = notifier;
        }

        public async Task<BookingResponse> Handle(UpdateBookingCommand request, CancellationToken cancellationToken)
        {
            var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken);

            if (booking == null)
                throw new NotFoundException("Bron tapılmadı.");

            if (booking.OrganiserId != request.CurrentUserId && !request.IsAdmin)
                throw new ForbiddenException("Yalnız təşkilatçı bronu dəyişə bilər.");

            if (booking.Status is BookingStatus.Cancelled or BookingStatus.Rejected or BookingStatus.PaymentExpired)
                throw new ConflictException("Ləğv edilmiş və ya rədd edilmiş bron dəyişdirilə bilməz.");

            var bakuNow = BakuClock.Now;

            if (!request.IsAdmin && booking.StartTime - bakuNow < TimeSpan.FromHours(CustomerEditCutoffHours))
                throw new ConflictException(
                    $"Bronun başlamasına {CustomerEditCutoffHours} saatdan az qalıb və ya bron artıq başlayıb. " +
                    "Dəyişiklik üçün administrasiya ilə əlaqə saxlayın.");

            if (booking.EndTime < bakuNow)
                throw new ConflictException("Bitmiş bron dəyişdirilə bilməz.");

            var startChanged = (request.StartTime - booking.StartTime).Duration() >= TimeSpan.FromMinutes(1);
            if (startChanged && request.StartTime <= bakuNow)
                throw new ArgumentException("Başlanğıc vaxtı keçmişdə ola bilməz.");

            if (request.EndTime <= bakuNow)
                throw new ArgumentException("Bitmə vaxtı keçmişdə ola bilməz.");

            var endChanged = (request.EndTime - booking.EndTime).Duration() >= TimeSpan.FromMinutes(1);
            var targetRoomId = request.RoomId ?? booking.RoomId;
            var roomChanged = targetRoomId != booking.RoomId;
            var scheduleChanged = startChanged || endChanged || request.Type != booking.Type;
            var materialChange = scheduleChanged || roomChanged;

            var totalPrice = booking.TotalPrice;
            var roomName = booking.RoomName;

            if (materialChange || request.Participants != null)
            {
                var room = await _mediator.Send(new GetRoomByIdQuery(targetRoomId), cancellationToken);
                roomName = room.Name;

                if (materialChange)
                    BookingTypeRules.EnsureAllowed(room.Type, request.Type);

                var participants = request.Participants ?? booking.Participants;
                if (participants.Count > 0 && participants.Count > room.Capacity)
                    throw new ArgumentException(
                        $"İştirakçıların sayı otağın tutumunu ({room.Capacity}) aşa bilməz.");

                if (materialChange)
                {
                    totalPrice = BookingPriceCalculator.Calculate(
                        request.Type, request.StartTime, request.EndTime, room.PricePerHour, room.PricePerMonth);

                    if (booking.Status == BookingStatus.AwaitingPayment || booking.PaymentStatus == BookingPaymentStatus.Paid)
                    {
                        if (!request.IsAdmin)
                            throw new ConflictException(
                                "Təsdiqlənmiş və ya ödənilmiş bronun vaxtını və ya otağını dəyişmək olmur. Bronu ləğv edib yenidən yaradın.");

                        if (totalPrice != booking.TotalPrice)
                            throw new ConflictException(
                                "Dəyişiklik qiyməti dəyişdirir, amma bron təsdiqlənib. Bronu ləğv edib yenidən yaradın.");
                    }
                }
            }

            await using var tx = await _context.BeginAsync(targetRoomId, cancellationToken);

            var hasOverlap = await _context.Bookings.AnyAsync(b =>
                b.Id != request.Id &&
                b.RoomId == targetRoomId &&
                (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.AwaitingPayment) &&
                b.StartTime < request.EndTime &&
                b.EndTime > request.StartTime,
                cancellationToken);

            if (hasOverlap)
                throw new ConflictException("Bu otaq seçilmiş vaxt aralığında artıq bron edilib.");

            var previous = BookingSnapshot.From(booking);
            var titleChanged = booking.Title != request.Title;
            var participantsChanged = request.Participants != null
                && !request.Participants.SequenceEqual(booking.Participants);

            booking.Title = request.Title;
            booking.RoomId = targetRoomId;
            booking.RoomName = roomName;
            booking.StartTime = request.StartTime;
            booking.EndTime = request.EndTime;
            booking.Type = request.Type;
            booking.TotalPrice = totalPrice;
            if (request.Participants != null)
                booking.Participants = request.Participants;

            if (!request.IsAdmin && booking.Status == BookingStatus.Confirmed && materialChange)
                booking.Status = BookingStatus.Pending;

            booking.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            if (materialChange || titleChanged || participantsChanged)
            {
                var awaitingApproval = booking.Status == BookingStatus.Pending;
                var notifyAdmin = !request.IsAdmin && materialChange && awaitingApproval;
                await _notifier.UpdatedAsync(booking, previous, request.IsAdmin, awaitingApproval, notifyAdmin);
            }

            return new BookingResponse(
                booking.Id, booking.RoomId, booking.RoomName, booking.OrganiserId, booking.OrganiserName,
                booking.Title, booking.StartTime, booking.EndTime, booking.Participants, booking.Status,
                booking.Type, booking.TotalPrice, Note: booking.Note, PaymentStatus: booking.PaymentStatus, PaymentDueAt: booking.PaymentDueAt);
        }
    }
}
