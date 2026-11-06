using MeetingRoomSystem.Web.Logging;

namespace MeetingRoomSystem.Web.ViewModels.Admin
{
    public class LogsViewModel
    {
        public string Date { get; set; } = string.Empty;
        public string Source { get; set; } = "all";
        public string Level { get; set; } = string.Empty;
        public string? User { get; set; }
        public string? Search { get; set; }
        public string? RequestId { get; set; }
        public bool OnlyRequests { get; set; }
        public bool OnlyBusiness { get; set; }
        public int Take { get; set; } = 300;

        public List<LogEntryDto> Entries { get; set; } = new();
        public int TotalMatched { get; set; }
        public bool WebFileFound { get; set; }
        public bool ApiFileFound { get; set; }
        public bool ApiError { get; set; }

        public int Requests => Entries.Count(e => e.Status != null);
        public int Errors => Entries.Count(e => e.Level is "ERR" or "FTL" || e.Status >= 500);
        public int Warnings => Entries.Count(e => e.Level == "WRN");
        public int AverageMs => Entries.Any(e => e.ElapsedMs != null) ? (int)Entries.Where(e => e.ElapsedMs != null).Average(e => e.ElapsedMs!.Value) : 0;
    }
}
