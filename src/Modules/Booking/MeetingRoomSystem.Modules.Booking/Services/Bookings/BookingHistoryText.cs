using System.Globalization;
using MeetingRoomSystem.Modules.Booking.Entities;
using BookingEntity = MeetingRoomSystem.Modules.Booking.Entities.Booking;

namespace MeetingRoomSystem.Modules.Booking.Services
{
    internal static class BookingHistoryText
    {
        private static string Money(decimal v) => v.ToString("0.##", CultureInfo.InvariantCulture) + " ₼";

        private static string Start(DateTime d, BookingType t) =>
            t == BookingType.Monthly ? d.ToString("dd.MM.yyyy") : d.ToString("dd.MM.yyyy HH:mm");

        private static string End(DateTime d, BookingType t) =>
            t == BookingType.Monthly ? d.AddDays(-1).ToString("dd.MM.yyyy") : d.ToString("dd.MM.yyyy HH:mm");

        public static string Summary(BookingEntity b) =>
            $"Otaq: {b.RoomName}\nVaxt: {Start(b.StartTime, b.Type)} – {End(b.EndTime, b.Type)}\nMəbləğ: {Money(b.TotalPrice)}";

        public static string? Diff(BookingSnapshot p, BookingEntity n)
        {
            var l = new List<string>();
            if (p.Title != n.Title) l.Add($"Başlıq: «{p.Title}» → «{n.Title}»");
            if (p.RoomName != n.RoomName) l.Add($"Otaq: {p.RoomName} → {n.RoomName}");
            if (p.StartTime != n.StartTime) l.Add($"Başlanğıc: {Start(p.StartTime, n.Type)} → {Start(n.StartTime, n.Type)}");
            if (p.EndTime != n.EndTime) l.Add($"Bitmə: {End(p.EndTime, n.Type)} → {End(n.EndTime, n.Type)}");
            if (p.TotalPrice != n.TotalPrice) l.Add($"Məbləğ: {Money(p.TotalPrice)} → {Money(n.TotalPrice)}");
            if (!p.Participants.SequenceEqual(n.Participants)) l.Add($"İştirakçı sayı: {p.Participants.Count} → {n.Participants.Count}");
            return l.Count == 0 ? null : string.Join("\n", l);
        }

        public static string? Wanted(BookingEntity b)
        {
            var l = new List<string>();
            var room = b.ChangeRoomName ?? b.RoomName;
            var start = b.ChangeStartTime ?? b.StartTime;
            var end = b.ChangeEndTime ?? b.EndTime;
            var price = b.ChangePrice ?? b.TotalPrice;

            if (room != b.RoomName) l.Add($"Otaq: {b.RoomName} → {room}");
            if (start != b.StartTime) l.Add($"Başlanğıc: {Start(b.StartTime, b.Type)} → {Start(start, b.Type)}");
            if (end != b.EndTime) l.Add($"Bitmə: {End(b.EndTime, b.Type)} → {End(end, b.Type)}");
            if (price != b.TotalPrice) l.Add($"Məbləğ: {Money(b.TotalPrice)} → {Money(price)}");
            return l.Count == 0 ? null : string.Join("\n", l);
        }

        public static bool IsExtension(BookingSnapshot p, BookingEntity n) =>
            p.StartTime == n.StartTime && p.RoomName == n.RoomName && p.Title == n.Title && n.EndTime > p.EndTime;

        public static string MoneyText(decimal v) => Money(v);
    }
}
