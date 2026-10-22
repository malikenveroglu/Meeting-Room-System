using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Modules.Booking.Services;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetRoomById;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Coworking.Commands.UpgradeSubscription
{
    public class UpgradeSubscriptionHandler : IRequestHandler<UpgradeSubscriptionCommand, BookingResponse>
    {
        private readonly IBookingsDbContext _context;
        private readonly IMediator _mediator;
        private readonly IBookingNotifier _notifier;

        public UpgradeSubscriptionHandler(IBookingsDbContext context, IMediator mediator, IBookingNotifier notifier)
        {
            _context = context;
            _mediator = mediator;
            _notifier = notifier;
        }

        public async Task<BookingResponse> Handle(UpgradeSubscriptionCommand request, CancellationToken cancellationToken)
        {
            var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.Id == request.BookingId, cancellationToken)
                ?? throw new NotFoundException("Abunəlik tapılmadı.");

            if (booking.OrganiserId != request.UserId)
                throw new ForbiddenException("Bu abunəliyin planını dəyişməyə icazəniz yoxdur.");

            if (!CoworkingSubscriptions.IsSubscription(booking))
                throw new ArgumentException("Bu bron coworking abunəliyi deyil.");

            if (booking.Status != BookingStatus.Confirmed || booking.PaymentStatus != BookingPaymentStatus.Paid)
                throw new ConflictException("Yalnız təsdiqlənmiş və ödənilmiş abunəliyin planı yüksəldilə bilər.");

            if (booking.FrozenAt != null)
                throw new ConflictException("Dondurulmuş abunəliyin planı dəyişdirilmir. Əvvəlcə abunəliyi aktiv edin.");

            if (booking.EndTime <= BakuClock.Now)
                throw new ConflictException("Abunəlik başa çatıb. «Yenilə» düyməsindən istifadə edin.");

            if (booking.ChangeStatus != null)
                throw new ConflictException("Bu abunəlik üçün gözləyən dəyişiklik sorğusu var. Əvvəlcə onu tamamlayın və ya geri çəkin.");

            var target = CoworkingSubscriptions.Find(request.Months)
                ?? throw new ArgumentException("Plan düzgün deyil. 6 və ya 12 ay seçin.");

            var current = CoworkingSubscriptions.PlanOf(booking)
                ?? throw new ConflictException("Abunəliyin cari planı müəyyən edilə bilmədi. İdarəetmə ilə əlaqə saxlayın.");

            if (target.Months <= current.Months)
                throw new ArgumentException("Yalnız daha uzun plana keçmək olar.");

            var difference = target.Price - booking.TotalPrice;
            if (difference <= 0m)
                throw new ConflictException("Seçilmiş plan cari ödənişdən baha deyil, yüksəltmə mümkün deyil. İdarəetmə ilə əlaqə saxlayın.");

            var newEnd = booking.FreezeCount == 0
                ? booking.StartTime.AddMonths(target.Months)
                : booking.EndTime.AddMonths(target.Months - current.Months);

            var room = await _mediator.Send(new GetRoomByIdQuery(booking.RoomId), cancellationToken);

            await using var tx = await _context.BeginAsync(booking.RoomId, cancellationToken);

            var overlapping = _context.Bookings.Where(b =>
                b.Id != booking.Id &&
                b.RoomId == booking.RoomId &&
                b.Type == BookingType.Monthly &&
                b.Title.StartsWith(CoworkingSubscriptions.TitlePrefix) &&
                (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.AwaitingPayment) &&
                b.StartTime < newEnd &&
                b.EndTime > booking.EndTime);

            if (await overlapping.AnyAsync(b => b.OrganiserId == request.UserId, cancellationToken))
                throw new ConflictException(
                    "Uzadılan müddətdə sizin başqa abunəliyiniz (və ya təsdiq/ödəniş gözləyən sorğunuz) var. Planı yüksəltmək mümkün deyil.");

            var holding = await overlapping
                .CountAsync(b => b.Status != BookingStatus.Pending && b.FrozenAt == null, cancellationToken);
            if (holding >= room.Capacity)
                throw new ConflictException("Uzadılan müddət üçün coworking-də boş yer qalmayıb.");

            BookingChangeRules.Set(
                booking, booking.RoomId, booking.RoomName, booking.StartTime, newEnd, target.Price,
                isExtension: true, planMonths: target.Months);

            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            await _notifier.ChangeRequestedAsync(booking);

            return new BookingResponse(
                booking.Id, booking.RoomId, booking.RoomName, booking.OrganiserId, booking.OrganiserName,
                booking.Title, booking.StartTime, booking.EndTime, booking.Participants, booking.Status,
                booking.Type, booking.TotalPrice, Note: booking.Note, PaymentStatus: booking.PaymentStatus,
                PaymentDueAt: booking.PaymentDueAt, CreatedAt: booking.CreatedAt,
                FrozenAt: booking.FrozenAt, FrozenRemainingDays: booking.FrozenRemainingDays,
                FreezeCount: booking.FreezeCount, PendingChange: BookingChangeDto.From(booking),
                Extension: BookingExtensionDto.From(booking));
        }
    }
}
