using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Shared.Contracts;

namespace MeetingRoomSystem.Modules.Booking.Services.Audit
{
    public record AuditEntryDto(
        long Id, DateTime At, string? ActorName, string EntityType, long EntityId, string? EntityKey, string EntityName,
        string Action, IReadOnlyList<AuditChange> Changes);

    public record AuditPageDto(IReadOnlyList<AuditEntryDto> Items, int Total, int Page, int PageSize);

    public interface IAuditTrail
    {
        Task RecordAsync(
            string entityType, long entityId, string entityName, string action,
            IReadOnlyList<AuditChange> changes, CancellationToken ct = default, string? entityKey = null);

        Task<AuditPageDto> ListAsync(
            string? entityType, long? entityId, string? entityKey, string? action, string? search,
            DateTime? fromUtc, DateTime? toUtc, int page, int pageSize, CancellationToken ct);
    }

    internal class AuditTrail : IAuditTrail
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        private readonly IBookingsDbContext _context;
        private readonly IHttpContextAccessor _http;
        private readonly ILogger<AuditTrail> _logger;

        public AuditTrail(IBookingsDbContext context, IHttpContextAccessor http, ILogger<AuditTrail> logger)
        {
            _context = context;
            _http = http;
            _logger = logger;
        }

        public async Task RecordAsync(
            string entityType, long entityId, string entityName, string action,
            IReadOnlyList<AuditChange> changes, CancellationToken ct = default, string? entityKey = null)
        {
            try
            {
                var user = _http.HttpContext?.User;
                string? actorId = null;
                string? actorName = "Sistem";
                if (user?.Identity?.IsAuthenticated == true)
                {
                    actorId = user.FindFirstValue(ClaimTypes.NameIdentifier);
                    actorName = Trim(user.FindFirstValue(ClaimTypes.Name) ?? user.Identity.Name, 200);
                }

                _context.AuditEntries.Add(new AuditEntry
                {
                    At = DateTime.UtcNow,
                    ActorId = actorId,
                    ActorName = actorName,
                    EntityType = entityType,
                    EntityId = entityId,
                    EntityKey = Trim(entityKey, 450),
                    EntityName = Trim(entityName, 300) ?? string.Empty,
                    Action = action,
                    ChangesJson = changes.Count == 0 ? null : JsonSerializer.Serialize(changes, Json),
                });

                await _context.SaveChangesAsync(ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Audit qeydi yazıla bilmədi: {EntityType} {EntityId}, hərəkət {Action}", entityType, entityId, action);
            }
        }

        public async Task<AuditPageDto> ListAsync(
            string? entityType, long? entityId, string? entityKey, string? action, string? search,
            DateTime? fromUtc, DateTime? toUtc, int page, int pageSize, CancellationToken ct)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 10, 100);

            var query = _context.AuditEntries.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(entityType)) query = query.Where(a => a.EntityType == entityType);
            if (entityId.HasValue) query = query.Where(a => a.EntityId == entityId.Value);
            if (!string.IsNullOrWhiteSpace(entityKey)) query = query.Where(a => a.EntityKey == entityKey);
            if (!string.IsNullOrWhiteSpace(action)) query = query.Where(a => a.Action == action);
            if (fromUtc.HasValue) query = query.Where(a => a.At >= fromUtc.Value);
            if (toUtc.HasValue) query = query.Where(a => a.At < toUtc.Value);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(a => a.EntityName.Contains(s) || (a.ActorName != null && a.ActorName.Contains(s))
                                         || (a.ChangesJson != null && a.ChangesJson.Contains(s)));
            }

            var total = await query.CountAsync(ct);
            var rows = await query
                .OrderByDescending(a => a.At).ThenByDescending(a => a.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .ToListAsync(ct);

            var items = rows.Select(a => new AuditEntryDto(
                a.Id, DateTime.SpecifyKind(a.At, DateTimeKind.Utc), a.ActorName, a.EntityType, a.EntityId, a.EntityKey, a.EntityName,
                a.Action, ReadChanges(a.ChangesJson))).ToList();

            return new AuditPageDto(items, total, page, pageSize);
        }

        private static IReadOnlyList<AuditChange> ReadChanges(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return Array.Empty<AuditChange>();
            try { return JsonSerializer.Deserialize<List<AuditChange>>(json, Json) ?? new List<AuditChange>(); }
            catch (JsonException) { return Array.Empty<AuditChange>(); }
        }

        private static string? Trim(string? value, int max)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            value = value.Trim();
            return value.Length <= max ? value : value.Substring(0, max);
        }
    }
}
