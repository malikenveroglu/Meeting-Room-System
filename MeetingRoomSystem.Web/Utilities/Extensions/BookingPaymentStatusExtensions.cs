using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.Utilities.Extensions
{
    public static class BookingPaymentStatusExtensions
    {
        public static string Label(this BookingPaymentStatus status) => status switch
        {
            BookingPaymentStatus.Paid => "Ödənilib",
            BookingPaymentStatus.Refunded => "Geri qaytarılıb",
            BookingPaymentStatus.Forfeited => "Geri qaytarılmır",
            BookingPaymentStatus.RefundPending => "Geri ödəniş gözləyir",
            _ => "Ödəniş tələb olunmur",
        };

        public static string BadgeClass(this BookingPaymentStatus status) => status switch
        {
            BookingPaymentStatus.Paid => "text-bg-success",
            BookingPaymentStatus.Refunded => "text-bg-info",
            BookingPaymentStatus.Forfeited => "text-bg-dark",
            BookingPaymentStatus.RefundPending => "text-bg-danger",
            _ => "text-bg-secondary",
        };
    }
}
