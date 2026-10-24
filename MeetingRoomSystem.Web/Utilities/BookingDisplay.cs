using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.Utilities
{
    public static class BookingDisplay
    {
        private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku");

        public static DateTime UtcToBaku(DateTime value) =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(value, DateTimeKind.Utc), Zone);

        public static string When(BookingDto b)
        {
            if (b.Type == BookingType.Monthly)
                return $"{b.StartTime:dd.MM.yyyy} – {b.EndTime.AddDays(-1):dd.MM.yyyy}";

            return b.StartTime.Date == b.EndTime.Date
                ? $"{b.StartTime:dd.MM.yyyy}, {b.StartTime:HH:mm} – {b.EndTime:HH:mm}"
                : $"{b.StartTime:dd.MM.yyyy HH:mm} – {b.EndTime:dd.MM.yyyy HH:mm}";
        }

        public const string EventTitlePrefix = "Tədbir E-";

        public static bool IsEventHall(BookingDto b) =>
            b.Title.StartsWith(EventTitlePrefix, StringComparison.Ordinal);

        public static string? EventCode(BookingDto b)
        {
            if (!IsEventHall(b)) return null;
            var end = b.Title.IndexOf(':');
            return end > 0 ? b.Title.Substring("Tədbir ".Length, end - "Tədbir ".Length) : null;
        }

        public static string EventTitle(BookingDto b)
        {
            var end = b.Title.IndexOf(':');
            return IsEventHall(b) && end > 0 ? b.Title.Substring(end + 1).TrimStart() : b.Title;
        }

        public const string CoworkingTitlePrefix = "Coworking abunəliyi";

        public static bool IsCoworkingSubscription(BookingDto b) =>
            b.Type == BookingType.Monthly && b.Title.StartsWith(CoworkingTitlePrefix, StringComparison.Ordinal);

        public static bool CanExtend(BookingDto b, DateTime nowBaku) =>
            b.Status == BookingStatus.Confirmed && b.EndTime > nowBaku && !IsCoworkingSubscription(b)
            && b.FrozenAt == null && b.PendingChange == null;

        public static string ExtensionEnd(BookingDto b, DateTime end) =>
            b.Type == BookingType.Monthly ? end.AddDays(-1).ToString("dd.MM.yyyy") : end.ToString("dd.MM.yyyy HH:mm");

        public static string? ExtensionOldEnd(BookingDto b) =>
            b.Extension is { } e ? ExtensionEnd(b, e.OriginalEndTime) : null;

        public static string? ExtensionInfo(BookingDto b)
        {
            if (b.Extension is not { } e) return null;
            return $"Uzadılıb ({e.Count} dəfə). Bitmə: {ExtensionEnd(b, e.OriginalEndTime)} → {ExtensionEnd(b, b.EndTime)}. " +
                   $"Məbləğ: {e.OriginalPrice:0.##} ₼ → {b.TotalPrice:0.##} ₼.";
        }

        public const int EditCutoffHours = 1;

        public static bool CanEdit(BookingDto b, DateTime nowBaku) =>
            b.Status is BookingStatus.Pending or BookingStatus.AwaitingPayment or BookingStatus.Confirmed
            && !IsCoworkingSubscription(b)
            && b.FrozenAt == null
            && b.StartTime - nowBaku >= TimeSpan.FromHours(EditCutoffHours)
            && b.PendingChange?.Status != BookingChangeStatus.AwaitingPayment;

        public static bool IsChangeAwaitingPayment(BookingDto b, DateTime utcNow) =>
            b.Status == BookingStatus.Confirmed
            && b.PendingChange is { Status: BookingChangeStatus.AwaitingPayment, DueAt: not null } c
            && DateTime.SpecifyKind(c.DueAt.Value, DateTimeKind.Utc) > utcNow;

        public static string ChangeWhen(BookingChangeDto c, BookingType type)
        {
            if (type == BookingType.Monthly)
                return $"{c.StartTime:dd.MM.yyyy} – {c.EndTime.AddDays(-1):dd.MM.yyyy}";

            return c.StartTime.Date == c.EndTime.Date
                ? $"{c.StartTime:dd.MM.yyyy}, {c.StartTime:HH:mm} – {c.EndTime:HH:mm}"
                : $"{c.StartTime:dd.MM.yyyy HH:mm} – {c.EndTime:dd.MM.yyyy HH:mm}";
        }

        public static bool IsActive(BookingDto b, DateTime nowBaku) =>
            b.Status is BookingStatus.Pending or BookingStatus.AwaitingPayment or BookingStatus.Confirmed
            && b.EndTime >= nowBaku;

        public static bool CanCancel(BookingDto b, DateTime nowBaku) => b.Status switch
        {
            BookingStatus.Pending or BookingStatus.AwaitingPayment => b.EndTime >= nowBaku,
            BookingStatus.Confirmed => b.StartTime > nowBaku,
            _ => false,
        };

        public static string CancelConfirm(BookingDto b, DateTime nowBaku, int fullRefundHours)
        {
            var text = $"«{b.Title}» bronunu ləğv etmək istədiyinizə əminsiniz?";

            if (b.Status == BookingStatus.AwaitingPayment)
                return text + " Otaq azad olunacaq.";

            if (b.Status == BookingStatus.Confirmed && b.PaymentStatus == BookingPaymentStatus.Paid)
            {
                return b.StartTime - nowBaku >= TimeSpan.FromHours(fullRefundHours)
                    ? text + $" Ödənilmiş {b.TotalPrice:0.##} ₼ tam geri qaytarılacaq."
                    : text + $" Başlamasına {fullRefundHours} saatdan az qalıb, ödənilmiş məbləğ geri qaytarılmayacaq.";
            }

            return text;
        }

        public static bool IsAwaitingPayment(BookingDto b, DateTime utcNow) =>
            b.Status == BookingStatus.AwaitingPayment && b.PaymentDueAt.HasValue
            && DateTime.SpecifyKind(b.PaymentDueAt.Value, DateTimeKind.Utc) > utcNow;

        public static int SecondsLeft(BookingDto b, DateTime utcNow)
        {
            if (!b.PaymentDueAt.HasValue) return 0;
            var due = DateTime.SpecifyKind(b.PaymentDueAt.Value, DateTimeKind.Utc);
            return (int)Math.Max(0, (due - utcNow).TotalSeconds);
        }

        public static string StatusCss(BookingStatus status) => status switch
        {
            BookingStatus.Confirmed => "ok",
            BookingStatus.Pending => "wait",
            BookingStatus.AwaitingPayment => "pay",
            BookingStatus.Rejected or BookingStatus.PaymentExpired => "bad",
            _ => "off",
        };
    }
}
