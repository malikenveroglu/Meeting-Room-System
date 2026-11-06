using MediatR;
using Microsoft.Extensions.Logging;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries;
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
        private readonly ILogger<BusinessLog> _biz;

        public UpdateBookingHandler(IBookingsDbContext context, IMediator mediator, IBookingNotifier notifier, ILogger<BusinessLog> biz)
        {
            _biz = biz;
            _context = context;
            _mediator = mediator;
            _notifier = notifier;
        }

        public async Task<BookingResponse> Handle(UpdateBookingCommand request, CancellationToken cancellationToken)
        {
            var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken);

            if (booking == null)
                throw new NotFoundException("Bron tapılmadı.");

            await _context.EnsureNotEventHallAsync(booking.Id, cancellationToken);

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
            var asChangeRequest = false;

            if (materialChange && booking.ChangeStatus != null && request.IsAdmin)
                throw new ConflictException(
                    "Bu bron üçün müştərinin dəyişiklik sorğusu gözləyir. Əvvəlcə onu təsdiqləyin və ya rədd edin.");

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
                        if (request.IsAdmin)
                        {
                            if (totalPrice != booking.TotalPrice)
                                throw new ConflictException(
                                    "Dəyişiklik qiyməti dəyişdirir, amma bron təsdiqlənib. Bronu ləğv edib yenidən yaradın.");
                        }
                        else
                        {
                            if (booking.Status == BookingStatus.AwaitingPayment)
                                throw new ConflictException(
                                    "Ödəniş gözləyən bronun vaxtını və ya otağını dəyişmək olmur. Ödəniş edin və ya bronu ləğv edib yenidən yaradın.");

                            if (CoworkingSubscriptions.IsSubscription(booking) || booking.FrozenAt != null)
                                throw new ConflictException("Coworking abunəliyinin vaxtı və ya yeri dəyişdirilə bilməz.");

                            if (booking.ChangeStatus == BookingChangeStatus.AwaitingPayment)
                                throw new ConflictException(
                                    "Əlavə ödəniş gözləyən dəyişiklik var. Əvvəlcə onu ödəyin və ya geri çəkin.");

                            if (request.Type != booking.Type)
                                throw new ConflictException("Ödənilmiş bronun tarif tipini dəyişmək olmur.");

                            asChangeRequest = true;
                        }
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

            if (asChangeRequest)
            {
                booking.Title = request.Title;
                if (request.Participants != null)
                    booking.Participants = request.Participants;

                BookingChangeRules.Set(booking, targetRoomId, roomName, request.StartTime, request.EndTime, totalPrice);

                await _context.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);

                _biz.LogInformation("Dəyişiklik sorğusu göndərildi: {Code}, istifadəçi {ActorId}, otaq {OldRoom} -> {NewRoom}, qiymət {OldPrice} -> {NewPrice} AZN",
                    booking.Code ?? booking.Id.ToString(), request.CurrentUserId, previous.RoomName, roomName, previous.TotalPrice, totalPrice);

                if (titleChanged || participantsChanged)
                    await _notifier.UpdatedAsync(booking, previous, false, false, false);
                await _notifier.ChangeRequestedAsync(booking);

                return ToResponse(booking);
            }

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

            if (materialChange)
                _biz.LogInformation("Bron dəyişdirildi: {Code}, icraçı {Role} {ActorId}, otaq {OldRoom} -> {NewRoom}, vaxt {OldStart:yyyy-MM-dd HH:mm} -> {NewStart:yyyy-MM-dd HH:mm}, qiymət {OldPrice} -> {NewPrice} AZN",
                    booking.Code ?? booking.Id.ToString(), request.IsAdmin ? "admin" : "təşkilatçı", request.CurrentUserId,
                    previous.RoomName, booking.RoomName, previous.StartTime, booking.StartTime, previous.TotalPrice, booking.TotalPrice);

            if (materialChange || titleChanged || participantsChanged)
            {
                var awaitingApproval = booking.Status == BookingStatus.Pending;
                var notifyAdmin = !request.IsAdmin && materialChange && awaitingApproval;
                await _notifier.UpdatedAsync(booking, previous, request.IsAdmin, awaitingApproval, notifyAdmin);

                if (!request.IsAdmin && !notifyAdmin && (titleChanged || participantsChanged))
                {
                    var parts = new List<string>();
                    if (titleChanged)
                        parts.Add($"Başlıq dəyişdi: «{previous.Title}» → «{booking.Title}».");
                    if (participantsChanged)
                        parts.Add($"İştirakçı siyahısı dəyişdi ({previous.Participants.Count} → {booking.Participants.Count} nəfər).");

                    await _notifier.CustomerActionAsync(booking, "Müştəri bronun məlumatlarını dəyişdi", string.Join(" ", parts), previous);
                }
            }

            return ToResponse(booking);
        }

        private static BookingResponse ToResponse(Entities.Booking booking) => new(
            booking.Id, booking.RoomId, booking.RoomName, booking.OrganiserId, booking.OrganiserName,
            booking.Title, booking.StartTime, booking.EndTime, booking.Participants, booking.Status,
            booking.Type, booking.TotalPrice, Note: booking.Note, PaymentStatus: booking.PaymentStatus,
            PaymentDueAt: booking.PaymentDueAt, CreatedAt: booking.CreatedAt,
            FrozenAt: booking.FrozenAt, FrozenRemainingDays: booking.FrozenRemainingDays,
            FreezeCount: booking.FreezeCount, PendingChange: BookingChangeDto.From(booking), Extension: BookingExtensionDto.From(booking));
    }
}
