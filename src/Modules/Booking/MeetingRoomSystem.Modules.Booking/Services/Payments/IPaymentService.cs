using MeetingRoomSystem.Modules.Booking.Entities;
using BookingEntity = MeetingRoomSystem.Modules.Booking.Entities.Booking;

namespace MeetingRoomSystem.Modules.Booking.Services.Payments
{
    public record PaymentStartResult(
        long PaymentId,
        long BookingId,
        decimal Amount,
        string Currency,
        string Provider,
        string? RedirectUrl,
        DateTime DueAt,
        bool IsDemo);

    public record PaymentCompleteResult(long PaymentId, long BookingId, PaymentState Status);

    public enum PaymentRefundOutcome
    {
        None = 0,
        Refunded = 1,
        Forfeited = 2,
        Pending = 3,
    }

    public record PaymentRefundInfo(PaymentRefundOutcome Outcome, decimal Amount);

    public interface IPaymentService
    {
        /// <summary>Təsdiqdən sonra ödəniş üçün verilən dəqiqə (Payments:WindowMinutes, default 15).</summary>
        int PaymentWindowMinutes { get; }

        /// <summary>Admin təsdiqləyəndə çağırılır: bron AwaitingPayment olur, otaq müddət ərzində tutulur.</summary>
        void BeginHold(BookingEntity booking);

        /// <summary>Müştəri ləğv edəndə pul tam qaytarılır, yoxsa qaytarılmır (Payments:FullRefundHours, default 24).</summary>
        bool IsFullRefund(BookingEntity booking, bool cancelledByAdmin);

        Task<PaymentStartResult> StartAsync(long bookingId, string userId, bool isAdmin, CancellationToken cancellationToken);

        Task<PaymentCompleteResult> CompleteDemoAsync(long paymentId, bool success, string userId, bool isAdmin, CancellationToken cancellationToken);

        /// <summary>Ödənilmiş bron ləğv olunanda çağırılır. Dəyişiklikləri yalnız izlənilən obyektlərə yazır, SaveChanges çağıran tərəfdədir.</summary>
        Task<PaymentRefundInfo> ProcessRefundAsync(BookingEntity booking, bool fullRefund, CancellationToken cancellationToken);
    }
}
