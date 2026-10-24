using System.Security.Claims;
using System.Text;
using Serilog;
using Serilog.Events;

namespace MeetingRoomSystem.Api.Logging
{
    public static class AppLogging
    {
        private const string OutputTemplate =
            "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {CorrelationId} {SourceContext} {Message:lj}{NewLine}{Exception}";

        private static readonly string[] QuietPrefixes = { "/uploads", "/swagger", "/health", "/api/notifications/summary", "/api/logs" };

        public static WebApplicationBuilder AddAppLogging(this WebApplicationBuilder builder, string appName)
        {
            var logPath = Path.Combine(builder.Environment.ContentRootPath, "logs", appName + "-.log");

            var logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
                .MinimumLevel.Override("System.Net.Http.HttpClient", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Query", LogEventLevel.Error)
                .MinimumLevel.Override("LuckyPennySoftware", LogEventLevel.Error)
                .ReadFrom.Configuration(builder.Configuration)
                .Enrich.FromLogContext()
                .WriteTo.Console(outputTemplate: OutputTemplate)
                .WriteTo.File(
                    logPath,
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 30,
                    shared: true,
                    encoding: Encoding.UTF8,
                    outputTemplate: OutputTemplate)
                .CreateLogger();

            Log.Logger = logger;
            builder.Host.UseSerilog(logger, dispose: true);

            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                Log.Fatal(e.ExceptionObject as Exception, "Tətbiq gözlənilmədən dayandı");
                Log.CloseAndFlush();
            };

            return builder;
        }

        public static WebApplication UseAppRequestLogging(this WebApplication app)
        {
            app.UseMiddleware<CorrelationIdMiddleware>();

            app.UseSerilogRequestLogging(options =>
            {
                options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} -> {StatusCode} in {Elapsed:0} ms by {UserName} ({ClientIp})";
                options.GetLevel = GetLevel;
                options.EnrichDiagnosticContext = (diagnostic, http) =>
                {
                    diagnostic.Set("UserName", UserName(http.User));
                    diagnostic.Set("ClientIp", http.Connection.RemoteIpAddress?.ToString() ?? "-");
                };
            });

            return app;
        }

        private static LogEventLevel GetLevel(HttpContext http, double elapsedMs, Exception? ex)
        {
            var status = http.Response.StatusCode;

            if (ex != null || status >= 500) return LogEventLevel.Error;
            if (IsQuiet(http.Request.Path)) return LogEventLevel.Verbose;
            if (status == 404) return LogEventLevel.Information;
            if (status >= 400) return LogEventLevel.Warning;
            if (elapsedMs > 3000) return LogEventLevel.Warning;
            return LogEventLevel.Information;
        }

        private static bool IsQuiet(PathString path)
        {
            if (Path.HasExtension(path.Value)) return true;
            foreach (var prefix in QuietPrefixes)
                if (path.StartsWithSegments(prefix, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public static string UserName(ClaimsPrincipal user)
        {
            if (user.Identity?.IsAuthenticated != true) return "anonim";

            return user.Identity.Name
                   ?? user.FindFirstValue(ClaimTypes.Name)
                   ?? user.FindFirstValue("unique_name")
                   ?? user.FindFirstValue(ClaimTypes.NameIdentifier)
                   ?? "naməlum";
        }
    }
}
