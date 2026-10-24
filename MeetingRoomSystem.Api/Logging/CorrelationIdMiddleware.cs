using System.Text.RegularExpressions;
using Serilog.Context;

namespace MeetingRoomSystem.Api.Logging
{
    /// <summary>
    /// Hər sorğuya qısa nömrə (Sorğu ID) verir. Web öz nömrəsini API-yə başlıqla göndərir, beləliklə eyni sorğunun
    /// Web və API qeydləri eyni nömrə ilə tapılır. Nömrə log faylında hər sətirdə yazılır.
    /// </summary>
    public class CorrelationIdMiddleware
    {
        public const string HeaderName = "X-Correlation-ID";
        public const string ItemKey = "CorrelationId";

        private static readonly Regex Valid = new("^[A-Za-z0-9-]{6,64}$", RegexOptions.Compiled);

        private readonly RequestDelegate _next;

        public CorrelationIdMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var id = context.Request.Headers[HeaderName].FirstOrDefault();
            if (string.IsNullOrEmpty(id) || !Valid.IsMatch(id))
                id = (System.Diagnostics.Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N"))[..8];

            context.Items[ItemKey] = id;
            context.Response.OnStarting(() =>
            {
                context.Response.Headers[HeaderName] = id;
                return Task.CompletedTask;
            });

            using (LogContext.PushProperty("CorrelationId", id))
            {
                await _next(context);
            }
        }
    }
}
