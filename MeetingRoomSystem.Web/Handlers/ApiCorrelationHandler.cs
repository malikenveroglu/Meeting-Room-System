using System.Diagnostics;
using MeetingRoomSystem.Web.Logging;

namespace MeetingRoomSystem.Web.Handlers
{
    public class ApiCorrelationHandler : DelegatingHandler
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<ApiCorrelationHandler> _logger;

        public ApiCorrelationHandler(IHttpContextAccessor httpContextAccessor, ILogger<ApiCorrelationHandler> logger)
        {
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (_httpContextAccessor.HttpContext?.Items[CorrelationIdMiddleware.ItemKey] is string id)
                request.Headers.TryAddWithoutValidation(CorrelationIdMiddleware.HeaderName, id);

            var started = Stopwatch.GetTimestamp();
            var path = request.RequestUri?.AbsolutePath ?? "?";

            try
            {
                var response = await base.SendAsync(request, cancellationToken);
                var status = (int)response.StatusCode;

                if (status >= 500)
                    _logger.LogError("API {Method} {Path} -> {StatusCode} in {Elapsed:0} ms", request.Method, path, status, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
                else if (status >= 400)
                    _logger.LogWarning("API {Method} {Path} -> {StatusCode} in {Elapsed:0} ms", request.Method, path, status, Stopwatch.GetElapsedTime(started).TotalMilliseconds);

                return response;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "API-yə qoşulmaq alınmadı: {Method} {Path}", request.Method, path);
                throw;
            }
        }
    }
}
