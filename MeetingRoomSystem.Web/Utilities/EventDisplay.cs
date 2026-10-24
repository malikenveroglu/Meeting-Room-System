using System.Globalization;

namespace MeetingRoomSystem.Web.Utilities
{
    public static class EventDisplay
    {
        private static readonly string[] MonthsShort =
            { "yan", "fev", "mar", "apr", "may", "iyn", "iyl", "avq", "sen", "okt", "noy", "dek" };

        private static readonly string[] MonthsFull =
            { "yanvar", "fevral", "mart", "aprel", "may", "iyun", "iyul", "avqust", "sentyabr", "oktyabr", "noyabr", "dekabr" };

        private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku");

        public static string MonthShort(DateTime d) => MonthsShort[d.Month - 1];

        public static string DateLong(DateTime d) => $"{d.Day} {MonthsFull[d.Month - 1]} {d.Year}";

        public static string TimeRange(DateTime start, DateTime end) => $"{start:HH:mm} – {end:HH:mm}";

        public static string Money(decimal value) =>
            value.ToString("0.00", CultureInfo.InvariantCulture) + " ₼";

        public static string CategoryKey(string? category) => category switch
        {
            "VIP" => "V",
            "Premium" => "P",
            _ => "S",
        };

        public static DateTime ToBaku(DateTime utc) =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

        public static string? ImageUrl(string? relative, string apiBase) =>
            string.IsNullOrWhiteSpace(relative) ? null : apiBase.TrimEnd('/') + relative;

        public static List<(string Time, string Text)> ParseProgram(string? text)
        {
            var result = new List<(string, string)>();
            if (string.IsNullOrWhiteSpace(text)) return result;

            foreach (var raw in text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var idx = raw.IndexOf('|');
                if (idx > 0) result.Add((raw[..idx].Trim(), raw[(idx + 1)..].Trim()));
                else result.Add(("", raw));
            }
            return result;
        }
    }
}
