namespace MeetingRoomSystem.Modules.Identity.Options
{
    public class PasswordResetOptions
    {
        public const string SectionName = "PasswordReset";

        public int ExpiresInMinutes { get; set; } = 60;

        public int CooldownSeconds { get; set; } = 60;
    }
}
