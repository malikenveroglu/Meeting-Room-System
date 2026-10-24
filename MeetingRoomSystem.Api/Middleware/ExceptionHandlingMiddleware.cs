using System.Net;
using System.Text.Json;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Api.Middleware
{
    public class ExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;

        public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                _logger.LogInformation("Sorğu istifadəçi tərəfindən dayandırıldı.");
            }
            catch (Exception ex)
            {
                if (IsExpected(ex))
                    _logger.LogWarning("Sorğu rədd edildi ({ExceptionType}): {Message}", ex.GetType().Name, ex.Message);
                else
                    _logger.LogError(ex, "Gözlənilməyən xəta: {Message}", ex.Message);

                await HandleExceptionAsync(context, ex);
            }
        }

        private static bool IsExpected(Exception ex) => ex is
            NotFoundException or ConflictException or ForbiddenException or UnauthorizedAccessException
            or FluentValidation.ValidationException or Microsoft.AspNetCore.Http.BadHttpRequestException or ArgumentException;

        private static Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            var (statusCode, message) = exception switch
            {
                NotFoundException => (HttpStatusCode.NotFound, exception.Message),
                ConflictException => (HttpStatusCode.Conflict, exception.Message),
                ForbiddenException => (HttpStatusCode.Forbidden, exception.Message),
                UnauthorizedAccessException => (HttpStatusCode.Unauthorized, exception.Message),
                FluentValidation.ValidationException validationEx =>
                    (HttpStatusCode.BadRequest, string.Join(" ", validationEx.Errors.Select(e => e.ErrorMessage))),
                Microsoft.AspNetCore.Http.BadHttpRequestException =>
                    (HttpStatusCode.BadRequest, "Sorğunun formatı düzgün deyil."),
                ArgumentException => (HttpStatusCode.BadRequest, exception.Message),
                _ => (HttpStatusCode.InternalServerError, "Daxili server xətası baş verdi."),
            };

            context.Response.ContentType = "application/json";
            context.Response.StatusCode = (int)statusCode;

            var correlationId = context.Items["CorrelationId"] as string;
            var payload = JsonSerializer.Serialize(new { error = message, correlationId });
            return context.Response.WriteAsync(payload);
        }
    }

    public static class ExceptionHandlingMiddlewareExtensions
    {
        public static IApplicationBuilder UseGlobalExceptionHandling(this IApplicationBuilder app)
            => app.UseMiddleware<ExceptionHandlingMiddleware>();
    }
}