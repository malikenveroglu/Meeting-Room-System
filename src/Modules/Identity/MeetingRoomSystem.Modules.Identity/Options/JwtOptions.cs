namespace MeetingRoomSystem.Modules.Identity.Options
{
    public class JwtOptions
    {
        public string Issuer { get; set; } = null!;
        public string Audience { get; set; } = null!;
        public string SecretKey { get; set; } = null!;
        public int ExpiresInHours { get; set; } = 8;
    }
}
