using System.Globalization;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MeetingRoomSystem.Modules.Identity.DTOs;
using MeetingRoomSystem.Modules.Identity.Features.Users.Queries.GetUserById;
using MeetingRoomSystem.Modules.Booking.Services.Coworking;
using MeetingRoomSystem.Modules.Booking.Services.Notifications;
using MeetingRoomSystem.Modules.Booking.Services.Payments;
using MeetingRoomSystem.Shared.Email;
using BookingEntity = MeetingRoomSystem.Modules.Booking.Entities.Booking;

namespace MeetingRoomSystem.Modules.Booking.Services
{
    internal class BookingNotifier : IBookingNotifier
    {
        private readonly IEmailSender _emailSender;
        private readonly IMediator _mediator;
        private readonly IConfiguration _configuration;
        private readonly ICoworkingQrService _qr;
        private readonly INotificationService _notifications;
        private readonly ILogger<BookingNotifier> _logger;

        public BookingNotifier(
            IEmailSender emailSender,
            IMediator mediator,
            IConfiguration configuration,
            ICoworkingQrService qr,
            INotificationService notifications,
            ILogger<BookingNotifier> logger)
        {
            _emailSender = emailSender;
            _mediator = mediator;
            _configuration = configuration;
            _qr = qr;
            _notifications = notifications;
            _logger = logger;
        }

        public Task RequestCreatedAsync(BookingEntity booking) => RunAsync(async () =>
        {
            var isSub = Entities.CoworkingSubscriptions.IsSubscription(booking);
            await NotifyUserAsync(booking.OrganiserId, isSub ? "Abunəlik sorğunuz göndərildi" : "Bron sorğunuz göndərildi",
                $"{booking.Title}. Admin təsdiqləyəndən sonra ödəniş linki göndəriləcək.", BookingUrl(booking));
            await NotifyAdminsAsync(isSub ? "Yeni abunəlik sorğusu" : "Yeni bron sorğusu",
                $"{booking.OrganiserName}: {booking.RoomName}, {booking.Title}", AdminBookingsUrl);

            var info = ToInfo(booking);

            var user = await FindUserAsync(booking.OrganiserId);
            if (user != null)
                await _emailSender.EnqueueAsync(EmailTemplates.BookingRequestReceived(user.Email, user.Name, info));

            await SendToAdminAsync(to =>
                EmailTemplates.NewBookingRequestForAdmin(to, booking.OrganiserName, info, AdminUrl));
        });

        public Task CreatedByAdminAsync(BookingEntity booking) => RunAsync(async () =>
        {
            await NotifyUserAsync(booking.OrganiserId, "Admin sizin üçün bron yaratdı",
                $"{booking.RoomName}, {booking.Title}", BookingUrl(booking));

            var user = await FindUserAsync(booking.OrganiserId);
            if (user != null)
                await _emailSender.EnqueueAsync(EmailTemplates.BookingCreatedByAdmin(user.Email, user.Name, ToInfo(booking)));
        });

        public Task ApprovedAsync(BookingEntity booking) => RunAsync(async () =>
        {
            await NotifyUserAsync(booking.OrganiserId, "Bronunuz təsdiqləndi", $"{booking.RoomName}, {booking.Title}", BookingUrl(booking));

            var user = await FindUserAsync(booking.OrganiserId);
            if (user != null)
                await _emailSender.EnqueueAsync(EmailTemplates.BookingApproved(user.Email, user.Name, ToInfo(booking)));
        });

        public Task RejectedAsync(BookingEntity booking) => RunAsync(async () =>
        {
            await NotifyUserAsync(booking.OrganiserId, "Sorğunuz rədd edildi",
                string.IsNullOrWhiteSpace(booking.RejectionReason) ? booking.Title : $"{booking.Title}. Səbəb: {booking.RejectionReason}", BookingUrl(booking));

            var user = await FindUserAsync(booking.OrganiserId);
            if (user != null)
                await _emailSender.EnqueueAsync(EmailTemplates.BookingRejected(
                    user.Email, user.Name, ToInfo(booking), booking.RejectionReason ?? string.Empty));
        });

        public Task CancelledAsync(BookingEntity booking, bool cancelledByAdmin) => RunAsync(async () =>
        {
            await NotifyUserAsync(booking.OrganiserId, "Bron ləğv edildi",
                cancelledByAdmin && !string.IsNullOrWhiteSpace(booking.RejectionReason)
                    ? $"{booking.Title}. Admin ləğv etdi, səbəb: {booking.RejectionReason}"
                    : booking.Title,
                BookingUrl(booking));
            if (!cancelledByAdmin)
                await NotifyAdminsAsync("Müştəri bronu ləğv etdi", $"{booking.OrganiserName}: {booking.RoomName}, {booking.Title}", AdminBookingsUrl);

            var info = ToInfo(booking);

            var user = await FindUserAsync(booking.OrganiserId);
            if (user != null)
                await _emailSender.EnqueueAsync(EmailTemplates.BookingCancelled(
                    user.Email, user.Name, info, cancelledByAdmin ? booking.RejectionReason : null));

            if (!cancelledByAdmin)
                await SendToAdminAsync(to => EmailTemplates.BookingCancelledForAdmin(to, booking.OrganiserName, info));
        });

        public Task UpdatedAsync(BookingEntity booking, BookingSnapshot previous, bool editedByAdmin, bool awaitingApproval, bool notifyAdmin) => RunAsync(async () =>
        {
            await NotifyUserAsync(booking.OrganiserId,
                awaitingApproval ? "Dəyişiklik sorğunuz göndərildi" : "Bronunuz yeniləndi",
                $"{booking.RoomName}, {booking.Title}", BookingUrl(booking));
            if (notifyAdmin)
                await NotifyAdminsAsync("Bron dəyişikliyi sorğusu", $"{booking.OrganiserName}: {booking.RoomName}, {booking.Title}", AdminBookingsUrl);

            var info = ToInfo(booking, withPrice: true);
            var previousInfo = ToInfo(previous);

            var user = await FindUserAsync(booking.OrganiserId);
            if (user != null)
                await _emailSender.EnqueueAsync(
                    EmailTemplates.BookingUpdated(user.Email, user.Name, info, editedByAdmin, awaitingApproval, previousInfo));

            if (notifyAdmin)
                await SendToAdminAsync(to =>
                    EmailTemplates.BookingChangeRequestForAdmin(to, booking.OrganiserName, info, previousInfo, AdminUrl));
        });

        public Task BulkCancelledAsync(string organiserId, IReadOnlyList<BookingEntity> bookings, string reason) => RunAsync(async () =>
        {
            if (bookings.Count > 0)
                await NotifyUserAsync(organiserId, $"{bookings.Count} bronunuz ləğv edildi",
                    string.IsNullOrWhiteSpace(reason) ? null : $"Səbəb: {reason}", "/Profile/Bookings");

            if (bookings.Count == 0) return;

            var user = await FindUserAsync(organiserId);
            if (user == null) return;

            var infos = bookings.OrderBy(b => b.StartTime).Select(x => ToInfo(x)).ToList();
            await _emailSender.EnqueueAsync(EmailTemplates.BookingsCancelledSummary(user.Email, user.Name, infos, reason));
        });

        public Task PaymentRequestedAsync(BookingEntity booking) => RunAsync(async () =>
        {
            await NotifyUserAsync(booking.OrganiserId, "Ödənişi tamamlayın",
                $"{booking.Title}. Yer sizin üçün qısa müddətə saxlanılır.", $"/Payment/Checkout/{booking.Id}");

            var user = await FindUserAsync(booking.OrganiserId);
            if (user == null) return;

            var left = (booking.PaymentDueAt ?? DateTime.UtcNow) - DateTime.UtcNow;
            var minutes = Math.Max(1, (int)Math.Ceiling(left.TotalMinutes));
            var payUrl = $"{(_configuration["WebClientUrl"] ?? "https://localhost:7100").TrimEnd('/')}/Payment/Checkout/{booking.Id}";

            await _emailSender.EnqueueAsync(EmailTemplates.PaymentRequest(
                user.Email, user.Name, ToInfo(booking, withPrice: true), minutes, payUrl));
        });

        public Task PaymentReceivedAsync(BookingEntity booking, decimal amount) => RunAsync(async () =>
        {
            var paidSub = Entities.CoworkingSubscriptions.IsSubscription(booking);
            await NotifyUserAsync(booking.OrganiserId, paidSub ? "Abunəliyiniz aktivdir" : "Ödəniş alındı",
                paidSub ? "Giriş QR kodunuz Abunəliklərim bölməsindədir." : $"{booking.Title}. Bron təsdiqləndi.",
                paidSub ? "/Profile/Subscriptions" : $"/Booking/Sent/{booking.Id}");
            await NotifyAdminsAsync("Ödəniş alındı", $"{booking.OrganiserName}: {booking.Title}, {amount.ToString("0.##", CultureInfo.InvariantCulture)} ₼", AdminBookingsUrl);

            var info = ToInfo(booking, withPrice: true);

            var user = await FindUserAsync(booking.OrganiserId);
            if (user != null)
            {
                if (Entities.CoworkingSubscriptions.IsSubscription(booking))
                {
                    var web = (_configuration["WebClientUrl"] ?? "https://localhost:7100").TrimEnd('/');
                    var token = _qr.CreateToken(booking.Id);
                    await _emailSender.EnqueueAsync(EmailTemplates.CoworkingSubscriptionActive(
                        user.Email, user.Name, info, amount, $"{web}/Qr/{token}/image", $"{web}/Qr/{token}"));
                }
                else
                {
                    await _emailSender.EnqueueAsync(EmailTemplates.PaymentConfirmed(user.Email, user.Name, info, amount));
                }
            }

            await SendToAdminAsync(to =>
                EmailTemplates.PaymentReceivedForAdmin(to, booking.OrganiserName, info, amount, AdminUrl));
        });

        public Task PaymentExpiredAsync(BookingEntity booking) => RunAsync(async () =>
        {
            await NotifyUserAsync(booking.OrganiserId, "Ödəniş vaxtı bitdi",
                $"{booking.Title}. Bron avtomatik ləğv edildi.", BookingUrl(booking));
            await NotifyAdminsAsync("Ödəniş vaxtı bitdi", $"{booking.OrganiserName}: {booking.Title}", AdminBookingsUrl);

            var info = ToInfo(booking);

            var user = await FindUserAsync(booking.OrganiserId);
            if (user != null)
                await _emailSender.EnqueueAsync(EmailTemplates.PaymentExpired(user.Email, user.Name, info));

            await SendToAdminAsync(to => EmailTemplates.PaymentExpiredForAdmin(to, booking.OrganiserName, info));
        });

        public Task PaymentRefundAsync(BookingEntity booking, PaymentRefundInfo refund) => RunAsync(async () =>
        {
            if (refund.Outcome != PaymentRefundOutcome.None)
                await NotifyUserAsync(booking.OrganiserId,
                    refund.Outcome == PaymentRefundOutcome.Refunded ? "Ödənişiniz geri qaytarılır"
                    : refund.Outcome == PaymentRefundOutcome.Forfeited ? "Ödəniş geri qaytarılmır" : "Geri ödəniş işlənir",
                    $"{booking.Title}" + (refund.Outcome == PaymentRefundOutcome.Refunded ? $", {refund.Amount.ToString("0.##", CultureInfo.InvariantCulture)} ₼" : ""),
                    "/Profile/Payments");

            if (refund.Outcome == PaymentRefundOutcome.None) return;

            var user = await FindUserAsync(booking.OrganiserId);
            if (user == null) return;

            var state = refund.Outcome switch
            {
                PaymentRefundOutcome.Refunded => "refunded",
                PaymentRefundOutcome.Forfeited => "forfeited",
                _ => "pending",
            };

            await _emailSender.EnqueueAsync(
                EmailTemplates.PaymentRefund(user.Email, user.Name, ToInfo(booking), refund.Amount, state));
        });

        public Task SubscriptionEndingAsync(BookingEntity booking, string renewPath) => RunAsync(async () =>
        {
            var lastDay = booking.EndTime.AddDays(-1);

            await NotifyUserAsync(booking.OrganiserId, "Abunəliyiniz tezliklə bitir",
                $"Coworking abunəliyiniz {lastDay:dd.MM.yyyy} tarixində bitir. Yeniləmək üçün basın.",
                renewPath, SubscriptionExpiryReminderService.KeyFor(booking.Id));

            var user = await FindUserAsync(booking.OrganiserId);
            if (user == null) return;

            var web = (_configuration["WebClientUrl"] ?? "https://localhost:7100").TrimEnd('/');
            await _emailSender.EnqueueAsync(EmailTemplates.CoworkingSubscriptionEnding(
                user.Email, user.Name, ToInfo(booking), lastDay.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture), $"{web}{renewPath}"));
        });

        public Task SubscriptionFrozenAsync(BookingEntity booking, bool byAdmin) => RunAsync(async () =>
        {
            if (byAdmin)
                await NotifyUserAsync(booking.OrganiserId, "Abunəliyiniz donduruldu",
                    $"{booking.Title}. Aktiv etdiyiniz gündən qalan {booking.FrozenRemainingDays} gün davam edəcək.",
                    "/Profile/Subscriptions");
            else
                await NotifyAdminsAsync("Abunəlik donduruldu", $"{booking.OrganiserName}: {booking.Title}", AdminCoworkingUrl);
        });

        public Task SubscriptionUnfrozenAsync(BookingEntity booking, bool byAdmin) => RunAsync(async () =>
        {
            var lastDay = booking.EndTime.AddDays(-1);
            if (byAdmin)
                await NotifyUserAsync(booking.OrganiserId, "Abunəliyiniz yenidən aktivdir",
                    $"{booking.Title}. Yeni bitmə tarixi: {lastDay:dd.MM.yyyy}.", "/Profile/Subscriptions");
            else
                await NotifyAdminsAsync("Abunəlik yenidən aktiv edildi", $"{booking.OrganiserName}: {booking.Title}", AdminCoworkingUrl);
        });

        public async Task<bool> SubscriptionQrResendAsync(BookingEntity booking)
        {
            try
            {
                var user = await FindUserAsync(booking.OrganiserId);
                if (user == null) return false;

                var web = (_configuration["WebClientUrl"] ?? "https://localhost:7100").TrimEnd('/');
                var token = _qr.CreateToken(booking.Id);
                await _emailSender.EnqueueAsync(EmailTemplates.CoworkingSubscriptionActive(
                    user.Email, user.Name, ToInfo(booking, withPrice: true), booking.TotalPrice,
                    $"{web}/Qr/{token}/image", $"{web}/Qr/{token}"));
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "QR emaili göndərilə bilmədi: bron {BookingId}", booking.Id);
                return false;
            }
        }

        private const string AdminCoworkingUrl = "/Admin/Coworking";
        private const string AdminBookingsUrl = "/Admin/Bookings";

        private static string BookingUrl(BookingEntity b) =>
            Entities.CoworkingSubscriptions.IsSubscription(b) ? "/Profile/Subscriptions" : "/Profile/Bookings";

        private async Task NotifyUserAsync(string userId, string title, string? body, string? url, string? dedupeKey = null)
        {
            try
            {
                await _notifications.AddForUserAsync(userId, title, body, url, dedupeKey);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Sayt daxili bildiriş yaradıla bilmədi: {UserId}", userId);
            }
        }

        private async Task NotifyAdminsAsync(string title, string? body, string? url)
        {
            try
            {
                await _notifications.AddForAdminsAsync(title, body, url);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Admin bildirişi yaradıla bilmədi.");
            }
        }

        private string AdminUrl =>
            $"{(_configuration["WebClientUrl"] ?? "https://localhost:7100").TrimEnd('/')}/Admin/Bookings";

        private async Task SendToAdminAsync(Func<string, EmailMessage> build)
        {
            var adminEmail = _configuration["Notifications:AdminEmail"];
            if (string.IsNullOrWhiteSpace(adminEmail))
            {
                _logger.LogWarning("Notifications:AdminEmail ayarı boşdur, admin bildirişi göndərilmədi.");
                return;
            }

            await _emailSender.EnqueueAsync(build(adminEmail.Trim()));
        }

        private async Task<UserDto?> FindUserAsync(string userId)
        {
            try
            {
                var user = await _mediator.Send(new GetUserByIdQuery(userId));
                return string.IsNullOrWhiteSpace(user.Email) ? null : user;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Bildiriş üçün istifadəçi tapılmadı: {UserId}", userId);
                return null;
            }
        }

        private async Task RunAsync(Func<Task> action)
        {
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Bron bildirişi göndərilə bilmədi.");
            }
        }

        private static BookingEmailInfo ToInfo(BookingEntity b, bool withPrice = false) =>
            BuildInfo(b.RoomName, b.StartTime, b.EndTime, b.Title, b.Participants, b.TotalPrice, withPrice);

        private static BookingEmailInfo ToInfo(BookingSnapshot s) =>
            BuildInfo(s.RoomName, s.StartTime, s.EndTime, s.Title, s.Participants, s.TotalPrice, withPrice: true);

        private static BookingEmailInfo BuildInfo(
            string roomName, DateTime start, DateTime end, string title,
            IReadOnlyList<string> participants, decimal price, bool withPrice)
        {
            var inv = CultureInfo.InvariantCulture;
            var dateText = start.Date == end.Date
                ? start.ToString("dd.MM.yyyy", inv)
                : $"{start.ToString("dd.MM.yyyy", inv)} – {end.ToString("dd.MM.yyyy", inv)}";
            var timeText = $"{start.ToString("HH:mm", inv)} – {end.ToString("HH:mm", inv)}";

            return new BookingEmailInfo(roomName, dateText, timeText, title, participants, withPrice ? price : null);
        }
    }
}
