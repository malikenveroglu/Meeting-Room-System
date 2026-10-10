using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MeetingRoomSystem.Web.ViewModels.Accounts;

namespace MeetingRoomSystem.Web.Utilities.RateLimiting
{
    [AttributeUsage(AttributeTargets.Method)]
    public class RateLimitAttribute : ActionFilterAttribute
    {
        private readonly string _policy;

        public RateLimitAttribute(string policy)
        {
            _policy = policy;
        }

        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            if (!context.ModelState.IsValid)
            {
                await next();
                return;
            }

            var service = context.HttpContext.RequestServices.GetRequiredService<RateLimitService>();
            var ip = context.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            bool allowed;
            TimeSpan retryAfter;

            switch (_policy)
            {
                case "Login":
                    var userName = context.ActionArguments.Values
                        .OfType<LoginVM>()
                        .FirstOrDefault()?.UserName?.Trim().ToLowerInvariant() ?? string.Empty;

                    allowed = service.TryAcquire("LoginIp", ip, out retryAfter);
                    if (allowed)
                        allowed = service.TryAcquire("Login", $"{ip}|{userName}", out retryAfter);
                    break;

                case "ChangePassword":
                    var userId = context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? ip;
                    allowed = service.TryAcquire("ChangePassword", userId, out retryAfter);
                    break;

                default:
                    allowed = service.TryAcquire(_policy, ip, out retryAfter);
                    break;
            }

            if (allowed)
            {
                await next();
                return;
            }

            var seconds = (int)Math.Ceiling(retryAfter.TotalSeconds);
            context.HttpContext.Response.Headers["Retry-After"] = seconds.ToString();

            var waitText = seconds < 60
                ? $"{seconds} saniyə"
                : $"{(int)Math.Ceiling(seconds / 60.0)} dəqiqə";
            var message = $"Çox cəhd edildi. {waitText} sonra yenidən cəhd edin.";

            if (context.Controller is Controller controller)
            {
                context.ModelState.AddModelError(string.Empty, message);
                object? model = context.ActionArguments.Values.FirstOrDefault();
                context.Result = controller.View(model);
            }
            else
            {
                context.Result = new StatusCodeResult(StatusCodes.Status429TooManyRequests);
            }
        }
    }
}