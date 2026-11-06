namespace MeetingRoomSystem.Web.Utilities.RateLimiting
{
    public class RateLimitRule
    {
        public int PermitLimit { get; set; }
        public int WindowMinutes { get; set; }
    }

    public class RateLimitingOptions
    {
        public RateLimitRule Login { get; set; } = new() { PermitLimit = 5, WindowMinutes = 5 };

        public RateLimitRule LoginIp { get; set; } = new() { PermitLimit = 30, WindowMinutes = 5 };

        public RateLimitRule Register { get; set; } = new() { PermitLimit = 10, WindowMinutes = 60 };

        public RateLimitRule Resend { get; set; } = new() { PermitLimit = 5, WindowMinutes = 10 };

        public RateLimitRule ForgotPassword { get; set; } = new() { PermitLimit = 3, WindowMinutes = 15 };

        public RateLimitRule ResetPassword { get; set; } = new() { PermitLimit = 5, WindowMinutes = 15 };

        public RateLimitRule ChangePassword { get; set; } = new() { PermitLimit = 5, WindowMinutes = 15 };

        public RateLimitRule Contact { get; set; } = new() { PermitLimit = 3, WindowMinutes = 10 };

        public RateLimitRule RoomSearch { get; set; } = new() { PermitLimit = 60, WindowMinutes = 1 };
    }
}