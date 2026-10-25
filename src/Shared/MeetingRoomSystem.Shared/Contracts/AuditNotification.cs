using System.Globalization;
using MediatR;

namespace MeetingRoomSystem.Shared.Contracts
{
    public record AuditChange(string Field, string? OldValue, string? NewValue);

    public record AuditNotification(
        string EntityType,
        long EntityId,
        string EntityName,
        string Action,
        IReadOnlyList<AuditChange> Changes) : INotification;

    public static class AuditEntityTypes
    {
        public const string Room = "Room";
        public const string Event = "Event";
    }

    public static class AuditActions
    {
        public const string Created = "Created";
        public const string Updated = "Updated";
        public const string Archived = "Archived";
        public const string Restored = "Restored";
        public const string Deleted = "Deleted";
        public const string Cancelled = "Cancelled";
        public const string ImageChanged = "ImageChanged";
    }

    public class AuditChangeList
    {
        private const int MaxValueLength = 200;
        private readonly List<AuditChange> _items = new();

        public int Count => _items.Count;

        public IReadOnlyList<AuditChange> Items => _items;

        public AuditChangeList Diff(string field, object? oldValue, object? newValue)
        {
            var o = Format(oldValue);
            var n = Format(newValue);
            if (!string.Equals(o, n, StringComparison.Ordinal))
                _items.Add(new AuditChange(field, o, n));
            return this;
        }

        public AuditChangeList Set(string field, object? value)
        {
            _items.Add(new AuditChange(field, null, Format(value)));
            return this;
        }

        public static string? Format(object? value)
        {
            var text = value switch
            {
                null => null,
                string s => s.Trim(),
                decimal d => d.ToString("0.##", CultureInfo.InvariantCulture),
                DateTime dt => dt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                bool b => b ? "bəli" : "xeyr",
                IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
                _ => value.ToString(),
            };

            if (string.IsNullOrWhiteSpace(text)) return null;
            return text.Length <= MaxValueLength ? text : text.Substring(0, MaxValueLength) + "…";
        }
    }
}
