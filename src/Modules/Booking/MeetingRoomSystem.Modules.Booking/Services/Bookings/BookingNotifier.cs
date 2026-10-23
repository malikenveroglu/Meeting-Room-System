using System.Globalization;
using System.Net;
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
        private readonly IBookingAudit _audit;
        private readonly ILogger<BookingNotifier> _logger;

        public BookingNotifier(
            IEmailSender emailSender,
            IMediator mediator,
            IConfiguration configuration,
            ICoworkingQrService qr,
            INotificationService notifications,
            IBookingAudit audit,
            ILogger<BookingNotifier> logger)
        {
            _emailSender = emailSender;
            _mediator = mediator;
            _configuration = configuration;
            _qr = qr;
            _notifications = notifications;
            _audit = audit;
            _logger = logger;
        }

        public Task RequestCreatedAsync(BookingEntity booking) => RunAsync(async () =>
        {
            await _audit.RecordAsync(booking, Entities.CoworkingSubscriptions.IsSubscription(booking) ? "Abunəlik sorğusu yaradıldı" : "Bron sorğusu yaradıldı", BookingHistoryText.Summary(booking));
            var isSub = Entities.CoworkingSubscriptions.IsSubscription(booking);
            await NotifyUserAsync(booking.OrganiserId, isSub ? "Abunəlik sorğunuz göndərildi" : "Bron sorğunuz göndərildi",
                $"{booking.Title}. Admin təsdiqləyəndən sonra ödəniş linki göndəriləcək.", BookingUrl(booking));
            await NotifyAdminsAsync(isSub ? "Yeni abunəlik sorğusu" : "Yeni bron sorğusu",
                $"{booking.OrganiserName}: {booking.RoomName}, {booking.Title}", AdminBookingUrl(booking));

            var info = ToInfo(booking);

            var user = await FindUserAsync(booking.OrganiserId);
            if (user != null)
                await _emailSender.EnqueueAsync(EmailTemplates.BookingRequestReceived(user.Email, user.Name, info));

            await SendToAdminAsync(to =>
                EmailTemplates.NewBookingRequestForAdmin(to, booking.OrganiserName, info, AdminUrl));
        });

        public Task CreatedByAdminAsync(BookingEntity booking) => RunAsync(async () =>
        {
            await _audit.RecordAsync(booking, "Admin bron yaratdı", BookingHistoryText.Summary(booking));
            await NotifyUserAsync(booking.OrganiserId, "Admin sizin üçün bron yaratdı",
                $"{booking.RoomName}, {booking.Title}", BookingUrl(booking));

            var user = await FindUserAsync(booking.OrganiserId);
            if (user != null)
                await _emailSender.EnqueueAsync(EmailTemplates.BookingCreatedByAdmin(user.Email, user.Name, ToInfo(booking)));
        });

        public Task ApprovedAsync(BookingEntity booking) => RunAsync(async () =>
        {
            await _audit.RecordAsync(booking, "Sorğu təsdiqləndi");
            await NotifyUserAsync(booking.OrganiserId, "Bronunuz təsdiqləndi", $"{booking.RoomName}, {booking.Title}", BookingUrl(booking));

            var user = await FindUserAsync(booking.OrganiserId);
            if (user != null)
                await _emailSender.EnqueueAsync(EmailTemplates.BookingApproved(user.Email, user.Name, ToInfo(booking)));
        });

        public Task RejectedAsync(BookingEntity booking) => RunAsync(async () =>
        {
            await _audit.RecordAsync(booking, "Sorğu rədd edildi", string.IsNullOrWhiteSpace(booking.RejectionReason) ? null : $"Səbəb: {booking.RejectionReason}");
            await NotifyUserAsync(booking.OrganiserId, "Sorğunuz rədd edildi",
                string.IsNullOrWhiteSpace(booking.RejectionReason) ? booking.Title : $"{booking.Title}. Səbəb: {booking.RejectionReason}", BookingUrl(booking));

            var user = await FindUserAsync(booking.OrganiserId);
            if (user != null)
                await _emailSender.EnqueueAsync(EmailTemplates.BookingRejected(
                    user.Email, user.Name, ToInfo(booking), booking.RejectionReason ?? string.Empty));
        });

        public Task CancelledAsync(BookingEntity booking, bool cancelledByAdmin) => RunAsync(async () =>
        {
            await _audit.RecordAsync(booking, "Bron ləğv edildi", cancelledByAdmin && !string.IsNullOrWhiteSpace(booking.RejectionReason) ? $"Səbəb: {booking.RejectionReason}" : null);
            await NotifyUserAsync(booking.OrganiserId, "Bron ləğv edildi",
                cancelledByAdmin && !string.IsNullOrWhiteSpace(booking.RejectionReason)
                    ? $"{booking.Title}. Admin ləğv etdi, səbəb: {booking.RejectionReason}"
                    : booking.Title,
                BookingUrl(booking));
            if (!cancelledByAdmin)
                await NotifyAdminsAsync("Müştəri bronu ləğv etdi", $"{booking.OrganiserName}: {booking.RoomName}, {booking.Title}", AdminBookingUrl(booking));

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
            await _audit.RecordAsync(booking, BookingHistoryText.IsExtension(previous, booking) ? "Bron uzadıldı" : "Bron məlumatları dəyişdirildi", BookingHistoryText.Diff(previous, booking));
            await NotifyUserAsync(booking.OrganiserId,
                awaitingApproval ? "Dəyişiklik sorğunuz göndərildi" : "Bronunuz yeniləndi",
                $"{booking.RoomName}, {booking.Title}", BookingUrl(booking));
            if (notifyAdmin)
                await NotifyAdminsAsync("Bron dəyişikliyi sorğusu", $"{booking.OrganiserName}: {booking.RoomName}, {booking.Title}", AdminBookingUrl(booking));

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
            foreach (var b in bookings)
                await _audit.RecordAsync(b, "Bron ləğv edildi (admin, toplu)", string.IsNullOrWhiteSpace(reason) ? null : $"Səbəb: {reason}");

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
            await _audit.RecordAsync(booking, "Sorğu təsdiqləndi, ödəniş gözlənilir", $"Ödəniləcək məbləğ: {BookingHistoryText.MoneyText(booking.TotalPrice)}");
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
            await _audit.RecordAsync(booking, "Ödəniş alındı", $"Məbləğ: {BookingHistoryText.MoneyText(amount)}");
            var paidSub = Entities.CoworkingSubscriptions.IsSubscription(booking);
            await NotifyUserAsync(booking.OrganiserId, paidSub ? "Abunəliyiniz aktivdir" : "Ödəniş alındı",
                paidSub ? "Giriş QR kodunuz Abunəliklərim bölməsindədir." : $"{booking.Title}. Bron təsdiqləndi.",
                BookingUrl(booking));
            await NotifyAdminsAsync("Ödəniş alındı", $"{booking.OrganiserName}: {booking.Title}, {amount.ToString("0.##", CultureInfo.InvariantCulture)} ₼", AdminBookingUrl(booking));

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
            await _audit.RecordAsync(booking, "Ödəniş vaxtı bitdi, bron ləğv edildi");
            await NotifyUserAsync(booking.OrganiserId, "Ödəniş vaxtı bitdi",
                $"{booking.Title}. Bron avtomatik ləğv edildi.", BookingUrl(booking));
            await NotifyAdminsAsync("Ödəniş vaxtı bitdi", $"{booking.OrganiserName}: {booking.Title}", AdminBookingUrl(booking));

            var info = ToInfo(booking);

            var user = await FindUserAsync(booking.OrganiserId);
            if (user != null)
                await _emailSender.EnqueueAsync(EmailTemplates.PaymentExpired(user.Email, user.Name, info));

            await SendToAdminAsync(to => EmailTemplates.PaymentExpiredForAdmin(to, booking.OrganiserName, info));
        });

        public Task ChangeRequestedAsync(BookingEntity booking) => RunAsync(async () =>
        {
            await _audit.RecordAsync(booking, booking.ChangeIsExtension ? "Uzatma sorğusu göndərildi" : "Dəyişiklik sorğusu göndərildi", BookingHistoryText.Wanted(booking));
            var wanted = ChangeInfo(booking);
            var current = ToInfo(booking, withPrice: true);

            var isExt = booking.ChangeIsExtension;

            await NotifyUserAsync(booking.OrganiserId, isExt ? "Uzatma sorğunuz göndərildi" : "Dəyişiklik sorğunuz göndərildi",
                $"{booking.Title}. Admin təsdiqləyənə qədər bron köhnə halında qalır.", BookingUrl(booking));
            await NotifyAdminsAsync(isExt ? "Ödənilmiş bron üçün uzatma sorğusu" : "Ödənilmiş bron üçün dəyişiklik sorğusu",
                isExt
                    ? $"{booking.OrganiserName}: {booking.RoomName}, {booking.Title}. Yeni bitmə: {booking.ChangeEndTime:dd.MM.yyyy HH:mm}"
                    : $"{booking.OrganiserName}: {booking.RoomName} → {booking.ChangeRoomName}, {booking.Title}", AdminBookingUrl(booking));

            var user = await FindUserAsync(booking.OrganiserId);
            if (user != null)
                await _emailSender.EnqueueAsync(EmailTemplates.BookingChangeNotice(
                    user.Email, "dəyişiklik sorğunuz göndərildi",
                    "Dəyişiklik sorğunuz göndərildi",
                    $"Salam, {Enc(user.Name)}! Dəyişiklik sorğunuz admin təsdiqinə göndərildi.",
                    current, wanted,
                    "Admin təsdiqləyənə qədər bronunuz köhnə vaxt və otaqla qüvvədə qalır. Qiymət fərqi varsa, təsdiqdən sonra bildiriləcək."));

            await SendToAdminAsync(to => EmailTemplates.BookingChangeNotice(
                to, isExt ? "ödənilmiş bron üçün uzatma sorğusu" : "ödənilmiş bron üçün dəyişiklik sorğusu",
                isExt ? "Uzatma sorğusu gözləyir" : "Dəyişiklik sorğusu gözləyir",
                isExt
                    ? $"<b>{WebUtility.HtmlEncode(booking.OrganiserName)}</b> ödənilmiş bronu uzatmaq istəyir. Bron təsdiqinizə qədər köhnə halında qalır."
                    : $"<b>{WebUtility.HtmlEncode(booking.OrganiserName)}</b> ödənilmiş bronun vaxtını və ya otağını dəyişmək istəyir. Bron təsdiqinizə qədər köhnə halında qalır.",
                current, wanted, null, "Sorğulara bax", AdminUrl));
        });

        public Task ChangeTopUpRequestedAsync(BookingEntity booking) => RunAsync(async () =>
        {
            await _audit.RecordAsync(booking, booking.ChangeIsExtension ? "Uzatma təsdiqləndi, əlavə ödəniş gözlənilir" : "Dəyişiklik təsdiqləndi, əlavə ödəniş gözlənilir", $"Əlavə ödəniş: {BookingHistoryText.MoneyText((booking.ChangePrice ?? booking.TotalPrice) - booking.TotalPrice)}");
            var diff = (booking.ChangePrice ?? booking.TotalPrice) - booking.TotalPrice;
            var diffText = diff.ToString("0.##", CultureInfo.InvariantCulture);

            await NotifyUserAsync(booking.OrganiserId, "Dəyişiklik təsdiqləndi, əlavə ödəniş edin",
                $"{booking.Title}. Fərq: {diffText} ₼. Ödəniş edilməsə dəyişiklik ləğv olunur.", $"/Payment/Checkout/{booking.Id}");

            var user = await FindUserAsync(booking.OrganiserId);
            if (user == null) return;

            var left = (booking.ChangeDueAt ?? DateTime.UtcNow) - DateTime.UtcNow;
            var minutes = Math.Max(1, (int)Math.Ceiling(left.TotalMinutes));
            var payUrl = $"{(_configuration["WebClientUrl"] ?? "https://localhost:7100").TrimEnd('/')}/Payment/Checkout/{booking.Id}";

            await _emailSender.EnqueueAsync(EmailTemplates.BookingChangeNotice(
                user.Email, "dəyişiklik təsdiqləndi, əlavə ödəniş gözlənilir", "Əlavə ödəniş gözlənilir",
                $"Salam, {Enc(user.Name)}! Dəyişiklik sorğunuz təsdiqləndi. Yeni vaxt/otağın qüvvəyə minməsi üçün <b>{diffText} ₼</b> fərqi {minutes} dəqiqə ərzində ödəyin.",
                ToInfo(booking, withPrice: true), ChangeInfo(booking),
                "Müddətdə ödəniş edilməsə dəyişiklik ləğv olunur, bronunuz köhnə halında qalır.",
                "Ödənişə keç", payUrl));
        });

        public Task ChangeAppliedAsync(BookingEntity booking, BookingSnapshot previous, decimal paidAmount) => RunAsync(async () =>
        {
            var appliedDiff = BookingHistoryText.Diff(previous, booking);
            await _audit.RecordAsync(booking, BookingHistoryText.IsExtension(previous, booking) ? "Uzatma qüvvəyə mindi" : "Dəyişiklik qüvvəyə mindi",
                paidAmount > 0 ? (appliedDiff == null ? string.Empty : appliedDiff + "\n") + $"Əlavə ödəniş: {BookingHistoryText.MoneyText(paidAmount)}" : appliedDiff);
            await NotifyUserAsync(booking.OrganiserId, "Bron dəyişikliyi qüvvəyə mindi",
                $"{booking.RoomName}, {booking.Title}", BookingUrl(booking));
            if (paidAmount > 0)
                await NotifyAdminsAsync("Əlavə ödəniş alındı",
                    $"{booking.OrganiserName}: {booking.Title}, {paidAmount.ToString("0.##", CultureInfo.InvariantCulture)} ₼", AdminBookingUrl(booking));

            var user = await FindUserAsync(booking.OrganiserId);
            if (user != null)
                await _emailSender.EnqueueAsync(EmailTemplates.BookingChangeNotice(
                    user.Email, "bron dəyişikliyi qüvvəyə mindi", "Bron dəyişikliyi qüvvəyə mindi",
                    $"Salam, {Enc(user.Name)}! Bronunuzun yeni vaxtı və otağı təsdiqləndi.",
                    ToInfo(previous), ToInfo(booking, withPrice: true),
                    "Bronunuz təsdiqlənmiş statusdadır."));
        });

        public Task ChangeClosedAsync(BookingEntity booking, string reason) => RunAsync(async () =>
        {
            await _audit.RecordAsync(booking, "Dəyişiklik/uzatma sorğusu bağlandı", reason);
            await NotifyUserAsync(booking.OrganiserId, "Dəyişiklik sorğusu bağlandı",
                $"{booking.Title}. {reason}", BookingUrl(booking));

            var user = await FindUserAsync(booking.OrganiserId);
            if (user != null)
                await _emailSender.EnqueueAsync(EmailTemplates.BookingChangeNotice(
                    user.Email, "dəyişiklik sorğusu bağlandı", "Dəyişiklik sorğusu bağlandı",
                    $"Salam, {Enc(user.Name)}! {WebUtility.HtmlEncode(reason)}",
                    null, ToInfo(booking, withPrice: true),
                    "Bronunuz köhnə vaxt və otaqla qüvvədə qalır."));
        });

        public Task ChangeWithdrawnAsync(BookingEntity booking) => RunAsync(async () =>
        {
            await _audit.RecordAsync(booking, "Dəyişiklik/uzatma sorğusu geri çəkildi");
            await NotifyAdminsAsync("Müştəri dəyişiklik sorğusunu geri çəkdi",
                $"{booking.OrganiserName}: {booking.RoomName}, {booking.Title}", AdminBookingUrl(booking));
        });

        public Task CustomerActionAsync(BookingEntity booking, string title, string details, BookingSnapshot? previous = null, bool recordHistory = false) => RunAsync(async () =>
        {
            if (recordHistory)
                await _audit.RecordAsync(booking, title, details);

            await NotifyAdminsAsync(title, $"{booking.OrganiserName}: {booking.RoomName}, {booking.Title}. {details}", AdminBookingUrl(booking));

            var current = ToInfo(booking, withPrice: true);
            var before = previous == null ? null : ToInfo(previous);

            await SendToAdminAsync(to => EmailTemplates.BookingChangeNotice(
                to, title, title,
                $"<b>{WebUtility.HtmlEncode(booking.OrganiserName)}</b>: {WebUtility.HtmlEncode(details)}",
                before, current, null, "Bronlara bax", AdminUrl));
        });

        private static BookingEmailInfo ChangeInfo(BookingEntity b) =>
            BuildInfo(b.ChangeRoomName ?? b.RoomName, b.ChangeStartTime ?? b.StartTime, b.ChangeEndTime ?? b.EndTime,
                b.Title, b.Participants, b.ChangePrice ?? b.TotalPrice, withPrice: true, b.Code);

        private static string Enc(string? name) => WebUtility.HtmlEncode(name ?? string.Empty);

        public Task PaymentRefundAsync(BookingEntity booking, PaymentRefundInfo refund) => RunAsync(async () =>
        {
            if (refund.Outcome != PaymentRefundOutcome.None)
                await _audit.RecordAsync(booking,
                    refund.Outcome == PaymentRefundOutcome.Refunded ? "Ödəniş geri qaytarıldı"
                    : refund.Outcome == PaymentRefundOutcome.Forfeited ? "Ödəniş geri qaytarılmır"
                    : "Geri ödəniş işlənir (gözləyir)",
                    $"Məbləğ: {BookingHistoryText.MoneyText(refund.Amount)}");

            if (refund.Outcome != PaymentRefundOutcome.None)
                await NotifyUserAsync(booking.OrganiserId,
                    refund.Outcome == PaymentRefundOutcome.Refunded ? "Ödənişiniz geri qaytarılır"
                    : refund.Outcome == PaymentRefundOutcome.Forfeited ? "Ödəniş geri qaytarılmır" : "Geri ödəniş işlənir",
                    $"{booking.Title}" + (refund.Outcome == PaymentRefundOutcome.Refunded ? $", {refund.Amount.ToString("0.##", CultureInfo.InvariantCulture)} ₼" : ""),
                    "/Profile/Payments");

            if (refund.Outcome == PaymentRefundOutcome.Pending)
                await NotifyAdminsAsync("Geri ödəniş alınmadı",
                    $"{booking.OrganiserName}: {booking.Title}, {refund.Amount.ToString("0.##", CultureInfo.InvariantCulture)} ₼. Geri ödənişi əl ilə yoxlayın.",
                    AdminBookingUrl(booking));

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
            await _audit.RecordAsync(booking, "Abunəlik donduruldu", booking.FrozenRemainingDays.HasValue ? $"Qalan gün: {booking.FrozenRemainingDays}" : null);
            if (byAdmin)
                await NotifyUserAsync(booking.OrganiserId, "Abunəliyiniz donduruldu",
                    $"{booking.Title}. Aktiv etdiyiniz gündən qalan {booking.FrozenRemainingDays} gün davam edəcək.",
                    BookingUrl(booking));
            else
                await NotifyAdminsAsync("Abunəlik donduruldu", $"{booking.OrganiserName}: {booking.Title}", AdminBookingUrl(booking));
        });

        public Task SubscriptionUnfrozenAsync(BookingEntity booking, bool byAdmin) => RunAsync(async () =>
        {
            await _audit.RecordAsync(booking, "Abunəlik yenidən aktiv edildi", $"Yeni bitmə tarixi: {booking.EndTime.AddDays(-1):dd.MM.yyyy}");
            var lastDay = booking.EndTime.AddDays(-1);
            if (byAdmin)
                await NotifyUserAsync(booking.OrganiserId, "Abunəliyiniz yenidən aktivdir",
                    $"{booking.Title}. Yeni bitmə tarixi: {lastDay:dd.MM.yyyy}.", BookingUrl(booking));
            else
                await NotifyAdminsAsync("Abunəlik yenidən aktiv edildi", $"{booking.OrganiserName}: {booking.Title}", AdminBookingUrl(booking));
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
                await _audit.RecordAsync(booking, "QR kod e-poçta yenidən göndərildi");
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

        // ?open={id}: səhifə açılan kimi həmin bronun detallar pəncərəsi göstərilir.
        private static string BookingUrl(BookingEntity b) =>
            (Entities.CoworkingSubscriptions.IsSubscription(b) ? "/Profile/Subscriptions" : "/Profile/Bookings") + $"?open={b.Id}";

        private static string AdminBookingUrl(BookingEntity b) =>
            (Entities.CoworkingSubscriptions.IsSubscription(b) ? AdminCoworkingUrl : AdminBookingsUrl) + $"?open={b.Id}";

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
            BuildInfo(b.RoomName, b.StartTime, b.EndTime, b.Title, b.Participants, b.TotalPrice, withPrice, b.Code);

        private static BookingEmailInfo ToInfo(BookingSnapshot s) =>
            BuildInfo(s.RoomName, s.StartTime, s.EndTime, s.Title, s.Participants, s.TotalPrice, withPrice: true, s.Code);

        private static BookingEmailInfo BuildInfo(
            string roomName, DateTime start, DateTime end, string title,
            IReadOnlyList<string> participants, decimal price, bool withPrice, string? code = null)
        {
            var inv = CultureInfo.InvariantCulture;
            var dateText = start.Date == end.Date
                ? start.ToString("dd.MM.yyyy", inv)
                : $"{start.ToString("dd.MM.yyyy", inv)} – {end.ToString("dd.MM.yyyy", inv)}";
            var timeText = $"{start.ToString("HH:mm", inv)} – {end.ToString("HH:mm", inv)}";

            return new BookingEmailInfo(roomName, dateText, timeText, title, participants, withPrice ? price : null, code);
        }
    }
}
