namespace MeetingRoomSystem.Modules.Identity.Entities
{
    public class PendingRegistration
    {
        public Guid Id { get; set; }

        public string Email { get; set; } = null!;
        public string NormalizedEmail { get; set; } = null!;

        public string Username { get; set; } = null!;
        public string NormalizedUsername { get; set; } = null!;

        public string Name { get; set; } = null!;
        public string Surname { get; set; } = null!;
        public string? Company { get; set; }

        public string PasswordHash { get; set; } = null!;

        public string TokenHash { get; set; } = null!;

        public DateTime CreatedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public DateTime LastSentAt { get; set; }
        public int SendCount { get; set; }
    }
}
