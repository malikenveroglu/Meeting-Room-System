using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Services;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetRoomById;
using MeetingRoomSystem.Shared.Exceptions;
using BookingEntity = MeetingRoomSystem.Modules.Booking.Entities.Booking;

namespace MeetingRoomSystem.Modules.Booking.Services.Payments
{
    internal class PaymentService : IPaymentService
    {
        private readonly IBookingsDbContext _context;
        private readonly IPaymentProvider _provider;
        private readonly IBookingNotifier _notifier;
        private readonly IConfiguration _configuration;
        private readonly ILogger<PaymentService> _logger;
        private readonly ILogger<BusinessLog> _biz;
        private readonly IMediator _mediator;

        public PaymentService(
            IBookingsDbContext context,
            IPaymentProvider provider,
            IBookingNotifier notifier,
            IConfiguration configuration,
            ILogger<PaymentService> logger,
            ILogger<BusinessLog> biz,
            IMediator mediator)
        {
            _biz = biz;
            _mediator = mediator;
            _context = context;
            _provider = provider;
            _notifier = notifier;
            _configuration = configuration;
            _logger = logger;
        }

        public int PaymentWindowMinutes =>
            int.TryParse(_configuration["Payments:WindowMinutes"], out var v) && v > 0 ? v : 15;

        private int FullRefundHours =>
            int.TryParse(_configuration["Payments:FullRefundHours"], out var v) && v >= 0 ? v : 24;

        public void BeginHold(BookingEntity booking)
        {
            booking.Status = BookingStatus.AwaitingPayment;
            booking.PaymentDueAt = DateTime.UtcNow.AddMinutes(PaymentWindowMinutes);
        }

        public bool IsFullRefund(BookingEntity booking, bool cancelledByAdmin)
        {
            if (cancelledByAdmin) return true;
            if (booking.Status != BookingStatus.Confirmed) return true;
            return booking.StartTime - BakuClock.Now >= TimeSpan.FromHours(FullRefundHours);
        }

        public async Task<PaymentStartResult> StartAsync(
            long bookingId, string userId, bool isAdmin, CancellationToken cancellationToken)
        {
            var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken)
                ?? throw new NotFoundException("Bron tapılmadı.");

            if (booking.OrganiserId != userId && !isAdmin)
                throw new ForbiddenException("Bu bron üçün ödəniş etməyə icazəniz yoxdur.");

            var isTopUp = IsTopUp(booking);

            if (booking.Status != BookingStatus.AwaitingPayment && !isTopUp)
                throw new ConflictException("Bu bron üçün ödəniş tələb olunmur, artıq ödənilib və ya müddəti bitib.");

            var dueAt = (isTopUp ? booking.ChangeDueAt : booking.PaymentDueAt) ?? DateTime.UtcNow;
            if (dueAt <= DateTime.UtcNow)
                throw new ConflictException(isTopUp
                    ? "Əlavə ödəniş müddəti bitib, dəyişiklik ləğv ediləcək. Bron köhnə halında qalır."
                    : "Ödəniş müddəti bitib, bron ləğv ediləcək.");

            var amountDue = isTopUp ? TopUpAmount(booking) : booking.TotalPrice;
            if (amountDue <= 0)
                throw new ConflictException("Bu bron üçün ödəniş tələb olunmur.");

            var payment = await _context.Payments
                .Where(p => p.BookingId == booking.Id && p.Status == PaymentState.Pending)
                .OrderByDescending(p => p.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (payment == null)
            {
                payment = new Payment
                {
                    BookingId = booking.Id,
                    UserId = booking.OrganiserId,
                    Amount = amountDue,
                    Currency = "AZN",
                    Provider = _provider.Name,
                };
                _context.Payments.Add(payment);
                await _context.SaveChangesAsync(cancellationToken);

                var init = await _provider.InitiateAsync(new PaymentInitRequest(
                    payment.Id, booking.Id, payment.Amount, payment.Currency,
                    isTopUp
                        ? $"{booking.RoomName} bronu #{booking.Id} - əlavə ödəniş"
                        : $"{booking.RoomName} bronu #{booking.Id}"), cancellationToken);

                payment.ProviderReference = init.ProviderReference;
                payment.CheckoutUrl = init.RedirectUrl;
                await _context.SaveChangesAsync(cancellationToken);
            }

            return new PaymentStartResult(
                payment.Id, booking.Id, payment.Amount, payment.Currency, payment.Provider,
                payment.CheckoutUrl, dueAt, _provider.SupportsDemoCompletion);
        }

        public async Task<PaymentCompleteResult> CompleteDemoAsync(
            long paymentId, bool success, string userId, bool isAdmin, CancellationToken cancellationToken)
        {
            if (!_provider.SupportsDemoCompletion)
                throw new ForbiddenException("Demo ödəniş bu mühitdə söndürülüb.");

            var payment = await _context.Payments.FirstOrDefaultAsync(p => p.Id == paymentId, cancellationToken)
                ?? throw new NotFoundException("Ödəniş tapılmadı.");

            if (payment.UserId != userId && !isAdmin)
                throw new ForbiddenException("Bu ödənişi təsdiqləməyə icazəniz yoxdur.");

            if (payment.Status != PaymentState.Pending)
                return new PaymentCompleteResult(payment.Id, payment.BookingId, payment.Status);

            var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.Id == payment.BookingId, cancellationToken)
                ?? throw new NotFoundException("Bron tapılmadı.");

            if (IsTopUp(booking))
                return await CompleteTopUpAsync(booking, payment, success, cancellationToken);

            if (booking.Status != BookingStatus.AwaitingPayment
                || (booking.PaymentDueAt.HasValue && booking.PaymentDueAt.Value <= DateTime.UtcNow))
            {
                payment.Status = PaymentState.Failed;
                payment.FailureReason = "Ödəniş müddəti bitib.";
                await _context.SaveChangesAsync(cancellationToken);
                throw new ConflictException("Ödəniş müddəti bitib, bron ləğv ediləcək.");
            }

            if (success)
            {
                payment.Status = PaymentState.Paid;
                payment.PaidAt = DateTime.UtcNow;

                booking.Status = BookingStatus.Confirmed;
                booking.PaymentStatus = BookingPaymentStatus.Paid;
                booking.PaymentDueAt = null;
                booking.RejectionReason = null;
                booking.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync(cancellationToken);

                _biz.LogInformation("Ödəniş qəbul edildi: bron {Code}, məbləğ {Amount} AZN, ödəniş #{PaymentId}",
                    booking.Code ?? booking.Id.ToString(), payment.Amount, payment.Id);

                await _notifier.PaymentReceivedAsync(booking, payment.Amount);
            }
            else
            {
                payment.Status = PaymentState.Failed;
                payment.FailureReason = "Ödəniş uğursuz oldu və ya ləğv edildi (demo).";

                booking.Status = BookingStatus.Cancelled;
                booking.PaymentDueAt = null;
                booking.RejectionReason = "Müştəri ödənişi ləğv etdi.";
                booking.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync(cancellationToken);

                _biz.LogInformation("Ödəniş uğursuz və ya ləğv edildi, bron ləğv olundu: bron {Code}, məbləğ {Amount} AZN, ödəniş #{PaymentId}",
                    booking.Code ?? booking.Id.ToString(), payment.Amount, payment.Id);

                await _notifier.CustomerActionAsync(booking, "Müştəri ödənişi ləğv etdi",
                    "Ödəniş uğursuz oldu və ya ləğv edildi, bron ləğv olundu, otaq azad edildi.", recordHistory: true);
            }

            return new PaymentCompleteResult(payment.Id, payment.BookingId, payment.Status);
        }

        public async Task<PaymentRefundInfo> ProcessRefundAsync(
            BookingEntity booking, bool fullRefund, CancellationToken cancellationToken)
        {
            if (booking.PaymentStatus != BookingPaymentStatus.Paid)
                return new PaymentRefundInfo(PaymentRefundOutcome.None, 0m);

            var payments = await _context.Payments
                .Where(p => p.BookingId == booking.Id && p.Status == PaymentState.Paid)
                .OrderByDescending(p => p.Id)
                .ToListAsync(cancellationToken);

            if (payments.Count == 0)
                return new PaymentRefundInfo(PaymentRefundOutcome.None, 0m);

            var total = payments.Sum(p => p.Amount - (p.RefundedAmount ?? 0m));

            if (!fullRefund)
            {
                booking.PaymentStatus = BookingPaymentStatus.Forfeited;
                _biz.LogInformation("Geri ödəniş verilmədi (gec ləğv): bron {Code}, məbləğ {Amount} AZN",
                    booking.Code ?? booking.Id.ToString(), total);
                return new PaymentRefundInfo(PaymentRefundOutcome.Forfeited, total);
            }

            var anyFailed = false;

            foreach (var payment in payments)
            {
                var remaining = payment.Amount - (payment.RefundedAmount ?? 0m);
                if (remaining <= 0m)
                {
                    payment.Status = PaymentState.Refunded;
                    continue;
                }

                try
                {
                    var result = await _provider.RefundAsync(payment.ProviderReference ?? string.Empty, remaining, cancellationToken);
                    if (result.Success)
                    {
                        payment.Status = PaymentState.Refunded;
                        payment.RefundedAt = DateTime.UtcNow;
                        payment.RefundedAmount = payment.Amount;
                        continue;
                    }

                    payment.Status = PaymentState.RefundFailed;
                    payment.FailureReason = result.Error;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Geri ödəniş alınmadı: bron {BookingId}, ödəniş {PaymentId}", booking.Id, payment.Id);
                    payment.Status = PaymentState.RefundFailed;
                    payment.FailureReason = "Provayderə qoşulmaq alınmadı.";
                }

                anyFailed = true;
            }

            if (anyFailed)
            {
                booking.PaymentStatus = BookingPaymentStatus.RefundPending;
                _biz.LogWarning("Geri ödəniş icra olunmadı, gözləyir: bron {Code}, məbləğ {Amount} AZN",
                    booking.Code ?? booking.Id.ToString(), total);
                return new PaymentRefundInfo(PaymentRefundOutcome.Pending, total);
            }

            booking.PaymentStatus = BookingPaymentStatus.Refunded;
            _biz.LogInformation("Geri ödəniş edildi: bron {Code}, məbləğ {Amount} AZN",
                booking.Code ?? booking.Id.ToString(), total);
            return new PaymentRefundInfo(PaymentRefundOutcome.Refunded, total);
        }

        public bool IsChangeDifferenceRefundable(BookingEntity booking)
        {
            var requestedAt = BakuClock.FromUtc(booking.ChangeRequestedAt ?? DateTime.UtcNow);
            return booking.StartTime - requestedAt >= TimeSpan.FromHours(FullRefundHours);
        }

        public async Task<PaymentRefundInfo> RefundDifferenceAsync(
            BookingEntity booking, decimal amount, bool refundable, CancellationToken cancellationToken)
        {
            if (amount <= 0m || booking.PaymentStatus != BookingPaymentStatus.Paid)
                return new PaymentRefundInfo(PaymentRefundOutcome.None, 0m);

            if (!refundable)
                return new PaymentRefundInfo(PaymentRefundOutcome.Forfeited, amount);

            var payments = await _context.Payments
                .Where(p => p.BookingId == booking.Id && p.Status == PaymentState.Paid)
                .OrderByDescending(p => p.Id)
                .ToListAsync(cancellationToken);

            var left = amount;
            var refunded = 0m;
            var failed = false;

            foreach (var payment in payments)
            {
                if (left <= 0m) break;

                var available = payment.Amount - (payment.RefundedAmount ?? 0m);
                var take = Math.Min(available, left);
                if (take <= 0m) continue;

                try
                {
                    var result = await _provider.RefundAsync(payment.ProviderReference ?? string.Empty, take, cancellationToken);
                    if (result.Success)
                    {
                        payment.RefundedAmount = (payment.RefundedAmount ?? 0m) + take;
                        payment.RefundedAt = DateTime.UtcNow;
                        if (payment.RefundedAmount >= payment.Amount)
                            payment.Status = PaymentState.Refunded;

                        left -= take;
                        refunded += take;
                        continue;
                    }

                    payment.FailureReason = $"Qismən geri ödəniş alınmadı ({take:0.##} AZN): {result.Error}";
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Qismən geri ödəniş alınmadı: bron {BookingId}, ödəniş {PaymentId}", booking.Id, payment.Id);
                    payment.FailureReason = $"Qismən geri ödəniş alınmadı ({take:0.##} AZN): provayderə qoşulmaq alınmadı.";
                }

                failed = true;
                break;
            }

            if (failed || left > 0m)
                return new PaymentRefundInfo(PaymentRefundOutcome.Pending, amount - refunded);

            return new PaymentRefundInfo(PaymentRefundOutcome.Refunded, refunded);
        }

        public async Task CancelOpenPaymentsAsync(long bookingId, string reason, CancellationToken cancellationToken)
        {
            var open = await _context.Payments
                .Where(p => p.BookingId == bookingId && p.Status == PaymentState.Pending)
                .ToListAsync(cancellationToken);

            foreach (var p in open)
            {
                p.Status = PaymentState.Failed;
                p.FailureReason = reason;
            }
        }

        private static bool IsTopUp(BookingEntity booking) =>
            booking.Status == BookingStatus.Confirmed && booking.ChangeStatus == BookingChangeStatus.AwaitingPayment;

        private static decimal TopUpAmount(BookingEntity booking) =>
            (booking.ChangePrice ?? booking.TotalPrice) - booking.TotalPrice;

        private async Task<PaymentCompleteResult> CompleteTopUpAsync(
            BookingEntity booking, Payment payment, bool success, CancellationToken cancellationToken)
        {
            if (booking.ChangeDueAt.HasValue && booking.ChangeDueAt.Value <= DateTime.UtcNow)
            {
                payment.Status = PaymentState.Failed;
                payment.FailureReason = "Əlavə ödəniş müddəti bitib.";
                BookingChangeRules.Clear(booking);
                await _context.SaveChangesAsync(cancellationToken);
                await _notifier.ChangeClosedAsync(booking, "Əlavə ödəniş müddətində edilmədi. Bron köhnə halında qalır.");
                throw new ConflictException("Əlavə ödəniş müddəti bitib, dəyişiklik ləğv edildi. Bron köhnə halında qalır.");
            }

            if (!success)
            {
                payment.Status = PaymentState.Failed;
                payment.FailureReason = "Əlavə ödəniş uğursuz oldu və ya ləğv edildi (demo).";
                BookingChangeRules.Clear(booking);
                await _context.SaveChangesAsync(cancellationToken);
                await _notifier.ChangeClosedAsync(booking, "Əlavə ödəniş ləğv edildi. Bron köhnə halında qalır.");
                await _notifier.CustomerActionAsync(booking, "Müştəri əlavə ödənişi ləğv etdi",
                    "Dəyişiklik/uzatma sorğusu bağlandı, bron köhnə halında qalır.");
                return new PaymentCompleteResult(payment.Id, payment.BookingId, payment.Status);
            }

            var targetRoomId = booking.ChangeRoomId ?? booking.RoomId;
            var newStart = booking.ChangeStartTime ?? booking.StartTime;
            var newEnd = booking.ChangeEndTime ?? booking.EndTime;

            await using var tx = await _context.BeginAsync(targetRoomId, cancellationToken);

            bool taken;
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
                taken = holding >= room.Capacity;
            }
            else
            {
                taken = await _context.Bookings.AnyAsync(b =>
                    b.Id != booking.Id &&
                    b.RoomId == targetRoomId &&
                    (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.AwaitingPayment) &&
                    b.FrozenAt == null &&
                    b.StartTime < newEnd &&
                    b.EndTime > newStart,
                    cancellationToken);
            }

            if (taken || (booking.ChangeIsExtension ? booking.EndTime <= BakuClock.Now : newStart <= BakuClock.Now))
            {
                payment.Status = PaymentState.Failed;
                payment.FailureReason = "Seçilmiş vaxt/otaq bu arada tutuldu.";
                BookingChangeRules.Clear(booking);
                await _context.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);
                await _notifier.ChangeClosedAsync(booking, "Seçdiyiniz otaq və ya vaxt bu arada başqa bron tərəfindən tutuldu. Ödəniş alınmadı, bron köhnə halında qalır.");
                throw new ConflictException("Seçdiyiniz otaq və ya vaxt bu arada tutuldu. Ödəniş alınmadı, bron köhnə halında qalır.");
            }

            var previous = BookingSnapshot.From(booking);
            payment.Status = PaymentState.Paid;
            payment.PaidAt = DateTime.UtcNow;

            BookingChangeRules.Apply(booking, keepCurrentPrice: false);

            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            await _notifier.ChangeAppliedAsync(booking, previous, payment.Amount);

            return new PaymentCompleteResult(payment.Id, payment.BookingId, payment.Status);
        }
    }
}
