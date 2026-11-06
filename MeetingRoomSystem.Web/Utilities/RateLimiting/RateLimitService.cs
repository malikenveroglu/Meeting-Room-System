using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace MeetingRoomSystem.Web.Utilities.RateLimiting
{
    public class RateLimitService : IDisposable
    {
        private readonly Dictionary<string, PartitionedRateLimiter<string>> _limiters;

        public RateLimitService(IOptions<RateLimitingOptions> options)
        {
            var o = options.Value;
            _limiters = new Dictionary<string, PartitionedRateLimiter<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["Login"] = CreateLimiter(o.Login),
                ["LoginIp"] = CreateLimiter(o.LoginIp),
                ["Register"] = CreateLimiter(o.Register),
                ["Resend"] = CreateLimiter(o.Resend),
                ["ForgotPassword"] = CreateLimiter(o.ForgotPassword),
                ["ResetPassword"] = CreateLimiter(o.ResetPassword),
                ["ChangePassword"] = CreateLimiter(o.ChangePassword),
                ["RoomSearch"] = CreateLimiter(o.RoomSearch),
                ["Contact"] = CreateLimiter(o.Contact),
            };
        }

        public bool TryAcquire(string policy, string key, out TimeSpan retryAfter)
        {
            retryAfter = TimeSpan.Zero;

            if (!_limiters.TryGetValue(policy, out var limiter))
                return true;

            using var lease = limiter.AttemptAcquire(key);
            if (lease.IsAcquired)
                return true;

            if (!lease.TryGetMetadata(MetadataName.RetryAfter, out retryAfter))
                retryAfter = TimeSpan.FromMinutes(1);

            return false;
        }

        private static PartitionedRateLimiter<string> CreateLimiter(RateLimitRule rule)
        {
            return PartitionedRateLimiter.Create<string, string>(key =>
                RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = rule.PermitLimit,
                    Window = TimeSpan.FromMinutes(rule.WindowMinutes),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));
        }

        public void Dispose()
        {
            foreach (var limiter in _limiters.Values)
                limiter.Dispose();
        }
    }
}