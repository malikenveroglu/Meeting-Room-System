namespace MeetingRoomSystem.Modules.Identity.Entities
{
    public static class UserBlocking
    {
        public static readonly DateTimeOffset BlockedUntil = new(9999, 12, 31, 0, 0, 0, TimeSpan.Zero);

        public static readonly DateTimeOffset BlockedThreshold = new(9000, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public static bool IsBlocked(AppUser user) =>
            user.LockoutEnd.HasValue && user.LockoutEnd.Value >= BlockedThreshold;
    }
}