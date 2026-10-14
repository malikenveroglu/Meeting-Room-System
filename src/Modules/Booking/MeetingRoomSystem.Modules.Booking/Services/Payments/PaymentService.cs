using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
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

        public PaymentService(
            IBookingsDbContext context,
            IPaymentProvider provider,
            IBookingNotifier notifier,
            IConfiguration configuration,
            ILogger<PaymentService> logger)
        {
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

            if (booking.Status != BookingStatus.AwaitingPayment)
                throw new ConflictException("Bu bron üçün ödəniş tələb olunmur, artıq ödənilib və ya müddəti bitib.");

            var dueAt = booking.PaymentDueAt ?? DateTime.UtcNow;
            if (dueAt <= DateTime.UtcNow)
                throw new ConflictException("Ödəniş müddəti bitib, bron ləğv ediləcək.");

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
                    Amount = booking.TotalPrice,
                    Currency = "AZN",
                    Provider = _provider.Name,
                };
                _context.Payments.Add(payment);
                await _context.SaveChangesAsync(cancellationToken);

                var init = await _provider.InitiateAsync(new PaymentInitRequest(
                    payment.Id, booking.Id, payment.Amount, payment.Currency,
                    $"{booking.RoomName} bronu #{booking.Id}"), cancellationToken);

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

                await _notifier.PaymentReceivedAsync(booking, payment.Amount);
            }
            else
            {
                payment.Status = PaymentState.Failed;
                payment.FailureReason = "Ödəniş uğursuz oldu (demo).";
                await _context.SaveChangesAsync(cancellationToken);
            }

            return new PaymentCompleteResult(payment.Id, payment.BookingId, payment.Status);
        }

        public async Task<PaymentRefundInfo> ProcessRefundAsync(
            BookingEntity booking, bool fullRefund, CancellationToken cancellationToken)
        {
            if (booking.PaymentStatus != BookingPaymentStatus.Paid)
                return new PaymentRefundInfo(PaymentRefundOutcome.None, 0m);

            var payment = await _context.Payments
                .Where(p => p.BookingId == booking.Id && p.Status == PaymentState.Paid)
                .OrderByDescending(p => p.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (payment == null)
                return new PaymentRefundInfo(PaymentRefundOutcome.None, 0m);

            if (!fullRefund)
            {
                booking.PaymentStatus = BookingPaymentStatus.Forfeited;
                return new PaymentRefundInfo(PaymentRefundOutcome.Forfeited, payment.Amount);
            }

            try
            {
                var result = await _provider.RefundAsync(payment.ProviderReference ?? string.Empty, payment.Amount, cancellationToken);
                if (result.Success)
                {
                    payment.Status = PaymentState.Refunded;
                    payment.RefundedAt = DateTime.UtcNow;
                    payment.RefundedAmount = payment.Amount;
                    booking.PaymentStatus = BookingPaymentStatus.Refunded;
                    return new PaymentRefundInfo(PaymentRefundOutcome.Refunded, payment.Amount);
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

            booking.PaymentStatus = BookingPaymentStatus.RefundPending;
            return new PaymentRefundInfo(PaymentRefundOutcome.Pending, payment.Amount);
        }
    }
}
