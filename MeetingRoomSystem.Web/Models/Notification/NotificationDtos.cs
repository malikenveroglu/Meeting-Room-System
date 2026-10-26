namespace MeetingRoomSystem.Web.Models
{
    public record NotificationDto(long Id, string Title, string? Body, string? Url, bool IsRead, DateTime CreatedAt);

    public record NotificationSummaryDto(int Unread, List<NotificationDto> Items);

    public record NotificationPageDto(List<NotificationDto> Items, int Page, int PageSize, int TotalCount, int Unread)
    {
        public int TotalPages => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    }
}
