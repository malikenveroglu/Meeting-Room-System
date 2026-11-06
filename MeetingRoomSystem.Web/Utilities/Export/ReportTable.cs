namespace MeetingRoomSystem.Web.Utilities.Export
{
    public enum ColumnKind
    {
        Text,
        Integer,
        Money,
        DateTime,
        Date
    }

    public record ReportColumn(string Header, ColumnKind Kind = ColumnKind.Text, float Weight = 1f);

    public class ReportTable
    {
        public string Title { get; init; } = "Hesabat";
        public DateTime GeneratedAt { get; init; }

        public List<(string Label, string Value)> Filters { get; } = new();

        public List<(string Label, string Value)> Summary { get; } = new();

        public List<ReportColumn> Columns { get; } = new();

        public List<object?[]> Rows { get; } = new();

        public object?[]? Totals { get; set; }

        public string? Note { get; set; }
    }
}