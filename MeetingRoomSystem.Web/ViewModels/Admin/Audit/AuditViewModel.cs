namespace MeetingRoomSystem.Web.ViewModels.Admin
{
    public class AuditChangeDto
    {
        public string Field { get; set; } = string.Empty;
        public string? OldValue { get; set; }
        public string? NewValue { get; set; }
    }

    public class AuditEntryDto
    {
        public long Id { get; set; }
        public DateTime At { get; set; }
        public string? ActorName { get; set; }
        public string EntityType { get; set; } = string.Empty;
        public long EntityId { get; set; }
        public string? EntityKey { get; set; }
        public string EntityName { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public List<AuditChangeDto> Changes { get; set; } = new();
    }

    public class AuditPageDto
    {
        public List<AuditEntryDto> Items { get; set; } = new();
        public int Total { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }

    public class AuditViewModel
    {
        public string EntityType { get; set; } = string.Empty;
        public long? EntityId { get; set; }
        public string? EntityKey { get; set; }
        public string Action { get; set; } = string.Empty;
        public string? Search { get; set; }
        public string? From { get; set; }
        public string? To { get; set; }
        public bool ApiError { get; set; }
        public AuditPageDto Page { get; set; } = new();

        public int TotalPages => Page.PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(Page.Total / (double)Page.PageSize));
    }
}
