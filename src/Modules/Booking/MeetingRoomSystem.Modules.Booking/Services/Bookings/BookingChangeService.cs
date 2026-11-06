using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Modules.Booking.Services.Payments;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetRoomById;
using MeetingRoomSystem.Shared.Exceptions;
using BookingEntity = MeetingRoomSystem.Modules.Booking.Entities.Booking;

namespace MeetingRoomSystem.Modules.Booking.Services
{
    internal class BookingChangeService : IBookingChangeService
    {
        private readonly IBookingsDbContext _context;
        private readonly IPaymentService _payments;
        private readonly IBookingNotifier _notifier;
        private readonly IMediator _mediator;

        public BookingChangeService(IBookingsDbContext context, IPaymentService payments, IBookingNotifier notifier, IMediator mediator)
        {
            _mediator = mediator;
            _context = context;
            _payments = payments;
            _notifier = notifier;
        }

        public async Task<BookingResponse> ApproveAsync(long bookingId, CancellationToken cancellationToken)
        {
            var booking = await LoadAsync(bookingId, cancellationToken);

            if (booking.ChangeStatus != BookingChangeStatus.Requested)
                throw new ConflictException("Bu bron üçün təsdiq gözləyən dəyişiklik sorğusu yoxdur.");

            if (booking.Status != BookingStatus.Confirmed || booking.PaymentStatus != BookingPaymentStatus.Paid)
                throw new ConflictException("Yalnız təsdiqlənmiş və ödənilmiş bron üçün dəyişiklik təsdiqlənə bilər.");

            var bakuNow = BakuClock.Now;
            var newStart = booking.ChangeStartTime ?? booking.StartTime;
            var newEnd = booking.ChangeEndTime ?? booking.EndTime;

            var expired = booking.ChangeIsExtension
                ? booking.EndTime <= bakuNow
                : booking.StartTime <= bakuNow || newStart <= bakuNow;

            if (expired)
                throw new ConflictException("Sorğunun vaxtı keçib, təsdiqlənə bilməz. Sorğunu rədd edin.");

            var targetRoomId = booking.ChangeRoomId ?? booking.RoomId;

            await using var tx = await _context.BeginAsync(targetRoomId, cancellationToken);

            if (CoworkingSubscriptions.IsSubscription(booking))
            {
                var room = await _mediator.Send(new GetRoomByIdQuery(targetRoomId), cancellationToken);
                var holding = await _context.Bookings.CountAsync(b =>
                    b.Id != booking.Id &&
                    b.RoomId == targetRoomId &&
                    b.Type == BookingType.Monthly &&
                    b.Title.StartsWith(CoworkingSubscriptions.TitlePrefix) &&
                    (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.AwaitingPayment) &&
                    b.FrozenAt == null &&
                    b.StartTime < newEnd &&
                    b.EndTime > booking.EndTime,
                    cancellationToken);

                if (holding >= room.Capacity)
                    throw new ConflictException("Yeni müddət üçün coworking-də boş yer qalmayıb. Sorğunu rədd edin.");
            }
            else
            {
                var taken = await _context.Bookings.AnyAsync(b =>
                    b.Id != booking.Id &&
                    b.RoomId == targetRoomId &&
                    (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.AwaitingPayment) &&
                    b.FrozenAt == null &&
                    b.StartTime < newEnd &&
                    b.EndTime > newStart,
                    cancellationToken);

                if (taken)
                    throw new ConflictException("Seçilmiş otaq və vaxt artıq başqa bronla doludur. Sorğunu rədd edin.");
            }

            var previous = BookingSnapshot.From(booking);
            var diff = (booking.ChangePrice ?? booking.TotalPrice) - booking.TotalPrice;

            if (diff > 0m)
            {
                booking.ChangeStatus = BookingChangeStatus.AwaitingPayment;
                booking.ChangeDueAt = DateTime.UtcNow.AddMinutes(_payments.PaymentWindowMinutes);
                booking.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);

                await _notifier.ChangeTopUpRequestedAsync(booking);
                return ToResponse(booking);
            }

            var refundable = _payments.IsChangeDifferenceRefundable(booking);
            var refund = diff < 0m
                ? await _payments.RefundDifferenceAsync(booking, -diff, refundable, cancellationToken)
                : new PaymentRefundInfo(PaymentRefundOutcome.None, 0m);

            var keepPrice = diff < 0m && refund.Outcome == PaymentRefundOutcome.Forfeited;
            BookingChangeRules.Apply(booking, keepPrice);

            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            await _notifier.ChangeAppliedAsync(booking, previous, 0m);
            if (refund.Outcome != PaymentRefundOutcome.None)
                await _notifier.PaymentRefundAsync(booking, refund);

            return ToResponse(booking);
        }

        public async Task<BookingResponse> RejectAsync(long bookingId, string reason, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Rədd səbəbi tələb olunur.");

            reason = reason.Trim();
            if (reason.Length > 300)
                throw new ArgumentException("Rədd səbəbi 300 simvoldan uzun ola bilməz.");

            var booking = await LoadAsync(bookingId, cancellationToken);

            if (booking.ChangeStatus == null)
                throw new ConflictException("Bu bron üçün gözləyən dəyişiklik sorğusu yoxdur.");

            BookingChangeRules.Clear(booking);
            await _payments.CancelOpenPaymentsAsync(booking.Id, "Dəyişiklik sorğusu rədd edildi.", cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            await _notifier.ChangeClosedAsync(booking, $"Admin dəyişikliyi rədd etdi. Səbəb: {reason}");
            return ToResponse(booking);
        }

        public async Task<BookingResponse> WithdrawAsync(
            long bookingId, string userId, bool isAdmin, CancellationToken cancellationToken)
        {
            var booking = await LoadAsync(bookingId, cancellationToken);

            if (booking.OrganiserId != userId && !isAdmin)
                throw new ForbiddenException("Yalnız təşkilatçı dəyişiklik sorğusunu geri çəkə bilər.");

            if (booking.ChangeStatus == null)
                throw new ConflictException("Bu bron üçün gözləyən dəyişiklik sorğusu yoxdur.");

            BookingChangeRules.Clear(booking);
            await _payments.CancelOpenPaymentsAsync(booking.Id, "Dəyişiklik sorğusu geri çəkildi.", cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            if (booking.OrganiserId == userId)
                await _notifier.ChangeWithdrawnAsync(booking);

            return ToResponse(booking);
        }

        private async Task<BookingEntity> LoadAsync(long bookingId, CancellationToken cancellationToken) =>
            await _context.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken)
                ?? throw new NotFoundException("Bron tapılmadı.");

        private static BookingResponse ToResponse(BookingEntity b) => new(
            b.Id, b.RoomId, b.RoomName, b.OrganiserId, b.OrganiserName,
            b.Title, b.StartTime, b.EndTime, b.Participants, b.Status,
            b.Type, b.TotalPrice, b.RejectionReason, b.CreatedAt, b.Note,
            b.PaymentStatus, b.PaymentDueAt, b.FrozenAt, b.FrozenRemainingDays, b.FreezeCount,
            BookingChangeDto.From(b), BookingExtensionDto.From(b));
    }
}
