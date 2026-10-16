using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Services.Notifications
{
    internal class NotificationService : INotificationService
    {
        private readonly IBookingsDbContext _db;

        public NotificationService(IBookingsDbContext db)
        {
            _db = db;
        }

        public Task AddForUserAsync(string userId, string title, string? body, string? url, string? dedupeKey = null, CancellationToken ct = default) =>
            AddAsync(new Notification { UserId = userId, ForAdmin = false }, title, body, url, dedupeKey, ct);

        public Task AddForAdminsAsync(string title, string? body, string? url, string? dedupeKey = null, CancellationToken ct = default) =>
            AddAsync(new Notification { ForAdmin = true }, title, body, url, dedupeKey, ct);

        public async Task<NotificationSummary> GetSummaryAsync(string userId, bool isAdmin, int take, CancellationToken ct = default)
        {
            var scope = Scope(userId, isAdmin);
            var unread = await scope.CountAsync(n => !n.IsRead, ct);
            var items = await scope
                .OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id)
                .Take(Math.Clamp(take, 1, 20))
                .Select(n => new NotificationDto(n.Id, n.Title, n.Body, n.Url, n.IsRead, n.CreatedAt))
                .ToListAsync(ct);

            return new NotificationSummary(unread, items);
        }

        public async Task<NotificationPage> ListAsync(string userId, bool isAdmin, int page, int pageSize, bool unreadOnly, CancellationToken ct = default)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 50);

            var scope = Scope(userId, isAdmin);
            var unread = await scope.CountAsync(n => !n.IsRead, ct);

            var query = unreadOnly ? scope.Where(n => !n.IsRead) : scope;
            var total = await query.CountAsync(ct);

            var items = await query
                .OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(n => new NotificationDto(n.Id, n.Title, n.Body, n.Url, n.IsRead, n.CreatedAt))
                .ToListAsync(ct);

            return new NotificationPage(items, page, pageSize, total, unread);
        }

        public async Task MarkReadAsync(long id, string userId, bool isAdmin, CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;
            await Scope(userId, isAdmin)
                .Where(n => n.Id == id && !n.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true).SetProperty(n => n.ReadAt, now), ct);
        }

        public async Task MarkAllReadAsync(string userId, bool isAdmin, CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;
            await Scope(userId, isAdmin)
                .Where(n => !n.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true).SetProperty(n => n.ReadAt, now), ct);
        }

        private IQueryable<Notification> Scope(string userId, bool isAdmin) =>
            isAdmin
                ? _db.Notifications.AsNoTracking().Where(n => n.ForAdmin)
                : _db.Notifications.AsNoTracking().Where(n => !n.ForAdmin && n.UserId == userId);

        private async Task AddAsync(Notification n, string title, string? body, string? url, string? dedupeKey, CancellationToken ct)
        {
            if (!string.IsNullOrEmpty(dedupeKey) && await _db.Notifications.AnyAsync(x => x.DedupeKey == dedupeKey, ct))
                return;

            n.Title = Cut(title, 200)!;
            n.Body = Cut(body, 1000);
            n.Url = Cut(url, 500);
            n.DedupeKey = string.IsNullOrEmpty(dedupeKey) ? null : Cut(dedupeKey, 100);

            _db.Notifications.Add(n);
            await _db.SaveChangesAsync(ct);
        }

        private static string? Cut(string? value, int max) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Length <= max ? value : value[..max];
    }
}
