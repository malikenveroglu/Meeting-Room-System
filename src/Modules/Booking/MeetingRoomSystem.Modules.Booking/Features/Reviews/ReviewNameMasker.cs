namespace MeetingRoomSystem.Modules.Booking.Features.Reviews
{
    public static class ReviewNameMasker
    {
        public static string Mask(string? fullName)
        {
            var parts = (fullName ?? string.Empty)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (parts.Length == 0) return "İstifadəçi";
            if (parts.Length == 1) return parts[0];

            return $"{parts[0]} {char.ToUpperInvariant(parts[^1][0])}.";
        }
    }
}
