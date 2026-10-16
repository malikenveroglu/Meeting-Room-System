namespace MeetingRoomSystem.Modules.Booking.Services.Notifications
{
    public record NotificationDto(long Id, string Title, string? Body, string? Url, bool IsRead, DateTime CreatedAt);

    public record NotificationSummary(int Unread, List<NotificationDto> Items);

    public record NotificationPage(List<NotificationDto> Items, int Page, int PageSize, int TotalCount, int Unread);

    public interface INotificationService
    {
        Task AddForUserAsync(string userId, string title, string? body, string? url, string? dedupeKey = null, CancellationToken ct = default);

        Task AddForAdminsAsync(string title, string? body, string? url, string? dedupeKey = null, CancellationToken ct = default);

        Task<NotificationSummary> GetSummaryAsync(string userId, bool isAdmin, int take, CancellationToken ct = default);

        Task<NotificationPage> ListAsync(string userId, bool isAdmin, int page, int pageSize, bool unreadOnly, CancellationToken ct = default);

        Task MarkReadAsync(long id, string userId, bool isAdmin, CancellationToken ct = default);

        Task MarkAllReadAsync(string userId, bool isAdmin, CancellationToken ct = default);
    }
}
