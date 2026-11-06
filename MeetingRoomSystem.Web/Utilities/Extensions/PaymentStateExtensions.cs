using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.Utilities.Extensions
{
    public static class PaymentStateExtensions
    {
        public static string Label(this PaymentState state) => state switch
        {
            PaymentState.Paid => "Ödənilib",
            PaymentState.Failed => "Uğursuz",
            PaymentState.Refunded => "Geri qaytarılıb",
            PaymentState.RefundFailed => "Geri ödəniş gözləyir",
            _ => "Gözləyir",
        };

        public static string CssClass(this PaymentState state) => state switch
        {
            PaymentState.Paid => "ok",
            PaymentState.Refunded => "pay",
            PaymentState.Failed => "bad",
            PaymentState.RefundFailed => "wait",
            _ => "off",
        };
    }
}
