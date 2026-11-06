using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MeetingRoomSystem.Web.Logging
{
    public record LogEntryDto(
        DateTimeOffset Time,
        string Level,
        string RequestId,
        string Source,
        string Context,
        string Message,
        string? Exception,
        string? User,
        int? Status,
        int? ElapsedMs);

    public record LogPageDto(List<LogEntryDto> Entries, int TotalMatched, bool FileFound);

    public record LogQuery(DateOnly Date, string? MinLevel, string? User, string? Search, string? RequestId, bool OnlyRequests, int Take, bool OnlyBusiness = false);

    public static class LogFileReader
    {
        public static readonly string[] Levels = { "VRB", "DBG", "INF", "WRN", "ERR", "FTL" };

        private static readonly Regex Line = new(
            @"^(\d{4}-\d\d-\d\d \d\d:\d\d:\d\d\.\d{3} [+-]\d\d:\d\d) \[([A-Z]{3})\] (\S*) (\S+) (.*)$",
            RegexOptions.Compiled);

        private static readonly Regex Http = new(
            @"^HTTP (\S+) (\S+) -> (\d{3}) in (\d+) ms by (.*) \((.*)\)$",
            RegexOptions.Compiled);

        private sealed class Raw
        {
            public DateTimeOffset Time;
            public string Level = "INF";
            public string Id = "";
            public string Context = "";
            public string Message = "";
            public StringBuilder? Exception;
        }

        public static LogPageDto Read(string logsDirectory, string source, LogQuery query)
        {
            var path = Path.Combine(logsDirectory, $"{source}-{query.Date:yyyyMMdd}.log");
            if (!File.Exists(path))
                return new LogPageDto(new List<LogEntryDto>(), 0, false);

            var minRank = Math.Max(0, Array.IndexOf(Levels, (query.MinLevel ?? "").ToUpperInvariant()));
            var take = Math.Clamp(query.Take, 1, 1000);
            var kept = new Queue<LogEntryDto>();
            var matched = 0;
            Raw? current = null;

            void Flush()
            {
                if (current == null) return;

                var entry = Convert(current, source);
                current = null;

                if (!Matches(entry, query, minRank)) return;

                matched++;
                kept.Enqueue(entry);
                if (kept.Count > take) kept.Dequeue();
            }

            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream, Encoding.UTF8);

            string? text;
            while ((text = reader.ReadLine()) != null)
            {
                var m = Line.Match(text);
                if (m.Success)
                {
                    Flush();
                    current = new Raw
                    {
                        Time = DateTimeOffset.ParseExact(m.Groups[1].Value, "yyyy-MM-dd HH:mm:ss.fff zzz", CultureInfo.InvariantCulture),
                        Level = m.Groups[2].Value,
                        Id = m.Groups[3].Value,
                        Context = m.Groups[4].Value,
                        Message = m.Groups[5].Value,
                    };
                }
                else if (current != null)
                {
                    (current.Exception ??= new StringBuilder()).AppendLine(text);
                }
            }
            Flush();

            var list = kept.Reverse().ToList();
            return new LogPageDto(list, matched, true);
        }

        private static LogEntryDto Convert(Raw raw, string source)
        {
            var context = raw.Context[(raw.Context.LastIndexOf('.') + 1)..];
            var http = Http.Match(raw.Message);

            if (http.Success)
            {
                return new LogEntryDto(
                    raw.Time, raw.Level, raw.Id, source, "HTTP",
                    $"{http.Groups[1].Value} {http.Groups[2].Value}",
                    null,
                    http.Groups[5].Value,
                    int.Parse(http.Groups[3].Value, CultureInfo.InvariantCulture),
                    int.Parse(http.Groups[4].Value, CultureInfo.InvariantCulture));
            }

            return new LogEntryDto(
                raw.Time, raw.Level, raw.Id, source, context, raw.Message,
                raw.Exception?.ToString().TrimEnd(), null, null, null);
        }

        private static bool Matches(LogEntryDto e, LogQuery q, int minRank)
        {
            if (Array.IndexOf(Levels, e.Level) < minRank) return false;
            if (q.OnlyRequests && e.Status == null) return false;
            if (q.OnlyBusiness && e.Context != "BusinessLog") return false;

            if (!string.IsNullOrWhiteSpace(q.RequestId) &&
                !string.Equals(e.RequestId, q.RequestId.Trim(), StringComparison.OrdinalIgnoreCase))
                return false;

            if (!string.IsNullOrWhiteSpace(q.User) &&
                (e.User == null || !e.User.Contains(q.User.Trim(), StringComparison.OrdinalIgnoreCase)))
                return false;

            if (!string.IsNullOrWhiteSpace(q.Search))
            {
                var s = q.Search.Trim();
                var hit = e.Message.Contains(s, StringComparison.OrdinalIgnoreCase)
                          || e.Context.Contains(s, StringComparison.OrdinalIgnoreCase)
                          || (e.Exception?.Contains(s, StringComparison.OrdinalIgnoreCase) ?? false);
                if (!hit) return false;
            }

            return true;
        }
    }
}
