namespace MeetingRoomSystem.Modules.Identity.Options
{
    public class RegistrationOptions
    {
        public const string SectionName = "Registration";

        public int ExpiresInHours { get; set; } = 24;

        public int ResendCooldownSeconds { get; set; } = 60;

        public int MaxSends { get; set; } = 5;

        public string WebBaseUrl { get; set; } = "https://localhost:7100";
    }
}
