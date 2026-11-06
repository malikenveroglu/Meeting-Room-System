using System.Threading.Channels;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using MeetingRoomSystem.Shared.Email;

namespace MeetingRoomSystem.Api.Email
{
    public class EmailBackgroundService : BackgroundService
    {
        private static readonly TimeSpan[] RetryDelays = { TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(20) };

        private static readonly Lazy<byte[]?> LogoBytes = new(LoadLogo);

        private readonly Channel<EmailMessage> _channel;
        private readonly SmtpOptions _options;
        private readonly ILogger<EmailBackgroundService> _logger;

        public EmailBackgroundService(
            Channel<EmailMessage> channel,
            IOptions<SmtpOptions> options,
            ILogger<EmailBackgroundService> logger)
        {
            _channel = channel;
            _options = options.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (LogoBytes.Value is null)
                _logger.LogWarning("ark-logo.png resursu tapılmadı, emaillər gəmi şəkli olmadan gedəcək. Mövcud resurslar: {Resources}",
                    string.Join(", ", typeof(EmailBackgroundService).Assembly.GetManifestResourceNames()));

            if (!_options.IsConfigured)
                _logger.LogWarning("SMTP ayarları doldurulmayıb (Smtp:Host / Smtp:FromAddress). Emaillər göndərilməyəcək.");

            await foreach (var message in _channel.Reader.ReadAllAsync(stoppingToken))
            {
                if (!_options.IsConfigured)
                {
                    _logger.LogWarning("Email göndərilmədi (SMTP qurulmayıb): {Subject}", message.Subject);
                    continue;
                }

                await SendWithRetryAsync(message, stoppingToken);
            }
        }

        private async Task SendWithRetryAsync(EmailMessage message, CancellationToken ct)
        {
            for (var attempt = 0; attempt <= RetryDelays.Length; attempt++)
            {
                try
                {
                    await SendAsync(message, ct);
                    _logger.LogInformation("Email göndərildi: {Subject}", message.Subject);
                    return;
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    if (attempt == RetryDelays.Length)
                    {
                        _logger.LogError(ex, "Email göndərilə bilmədi ({Attempts} cəhd): {Subject}", attempt + 1, message.Subject);
                        return;
                    }

                    _logger.LogWarning(ex, "Email göndərilmədi, təkrar cəhd olunacaq: {Subject}", message.Subject);
                    await Task.Delay(RetryDelays[attempt], ct);
                }
            }
        }

        private static byte[]? LoadLogo()
        {
            var assembly = typeof(EmailBackgroundService).Assembly;

            var resourceName = assembly.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith("ark-logo.png", StringComparison.OrdinalIgnoreCase));
            if (resourceName is null) return null;

            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream is null) return null;
            using var ms = new MemoryStream();
            stream.CopyTo(ms);
            return ms.ToArray();
        }

        private async Task SendAsync(EmailMessage message, CancellationToken ct)
        {
            var mime = new MimeMessage();
            mime.From.Add(new MailboxAddress(_options.FromName, _options.FromAddress));
            mime.To.Add(MailboxAddress.Parse(message.To));
            mime.Subject = message.Subject;

            var html = message.HtmlBody;
            var builder = new BodyBuilder();

            if (html.Contains("cid:ark-logo"))
            {
                if (LogoBytes.Value is { } logo)
                {
                    var image = builder.LinkedResources.Add("ark-logo.png", logo, ContentType.Parse("image/png"));
                    image.ContentId = MimeKit.Utils.MimeUtils.GenerateMessageId();
                    image.ContentDisposition = new ContentDisposition(ContentDisposition.Inline) { FileName = "ark-logo.png" };
                    html = html.Replace("cid:ark-logo", "cid:" + image.ContentId);
                    _logger.LogInformation("Gəmi şəkli emailə əlavə olundu ({Size} bayt): {ContentId}", logo.Length, image.ContentId);
                }
                else
                {
                    _logger.LogWarning("Gəmi şəkli tapılmadığı üçün email şəkilsiz göndərilir: {Subject}", message.Subject);
                }
            }

            builder.HtmlBody = html;
            mime.Body = builder.ToMessageBody();

            using var client = new MailKit.Net.Smtp.SmtpClient();
            await client.ConnectAsync(_options.Host, _options.Port, SecureSocketOptions.Auto, ct);

            if (!string.IsNullOrWhiteSpace(_options.Username))
                await client.AuthenticateAsync(_options.Username, _options.Password, ct);

            await client.SendAsync(mime, ct);
            await client.DisconnectAsync(true, ct);
        }
    }
}
