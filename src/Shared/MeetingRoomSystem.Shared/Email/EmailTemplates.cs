using System.Net;

namespace MeetingRoomSystem.Shared.Email
{
    public record EventEmailInfo(
        string Code,
        string Title,
        string DateText,
        string TimeText,
        string HallName,
        string? SpeakerName = null);

    public record EventTicketEmailLine(
        string SeatLabel,
        string Category,
        string HolderName,
        string TicketNo,
        string QrImageUrl,
        string QrPageUrl);

    public record BookingEmailInfo(
        string RoomName,
        string DateText,
        string TimeText,
        string? Title = null,
        IReadOnlyList<string>? Participants = null,
        decimal? Price = null,
        string? Code = null);

    public static class EmailTemplates
    {
        private const string Brand = "Ark Business Center";
        private const int MaxParticipantsShown = 10;
        private const string Parchment = "#F1E6CF";
        private const string InkBrown = "#2B1A0E";
        private const string Wood = "#4A2F1B";
        private const string WoodLight = "#8A5A32";
        private const string Lantern = "#F2C14E";

        private static readonly string ArkMark = $@"<div style=""width:120px;margin:0 auto;text-align:center;line-height:0;font-size:0;"">
<div style=""width:0;height:0;border-left:32px solid transparent;border-right:32px solid transparent;border-bottom:16px solid {Wood};margin:0 auto;""></div>
<div style=""width:52px;height:18px;background:{Wood};margin:0 auto;text-align:center;""><div style=""padding-top:7px;font-size:0;line-height:0;"">
<span style=""display:inline-block;width:5px;height:5px;border-radius:50%;background:{Parchment};margin:0 2px 0 0;""></span><span style=""display:inline-block;width:5px;height:5px;border-radius:50%;background:{Parchment};margin:0 7px 0 2px;""></span><span style=""display:inline-block;width:5px;height:5px;border-radius:50%;background:{Parchment};margin:0 2px 0 7px;""></span><span style=""display:inline-block;width:5px;height:5px;border-radius:50%;background:{Parchment};margin:0 0 0 2px;""></span>
</div></div>
<div style=""width:84px;height:0;border-top:16px solid {Wood};border-left:12px solid transparent;border-right:12px solid transparent;margin:0 auto;""></div>
<div style=""font-family:Georgia,serif;font-size:14px;line-height:12px;color:{WoodLight};letter-spacing:3px;padding-top:2px;"">~ ~ ~ ~ ~ ~ ~</div>
</div>";

        private static string E(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);

        private static string Layout(string heading, string introHtml, string bodyHtml = "", string? buttonText = null, string? buttonUrl = null)
        {
            var button = buttonUrl is null ? "" :
                $@"<p style=""text-align:center;margin:24px 0 8px;""><a href=""{E(buttonUrl)}"" style=""display:inline-block;background:{Wood};color:{Parchment};text-decoration:none;font-weight:bold;padding:12px 26px;border-radius:6px;"">{E(buttonText)}</a></p>
<p style=""text-align:center;font-size:12px;color:#5B3A22;margin:8px 0 0;"">Düymə işləmirsə, bu ünvanı brauzerinizə köçürün:<br><span style=""word-break:break-all;"">{E(buttonUrl)}</span></p>";

            return $@"<!DOCTYPE html>
<html lang=""az"">
<body style=""margin:0;padding:0;background:#E6DFCD;font-family:Georgia,'Times New Roman',serif;color:{InkBrown};"">
  <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""background:#E6DFCD;padding:24px 0;"">
    <tr><td align=""center"">
      <table role=""presentation"" width=""560"" cellpadding=""0"" cellspacing=""0"" style=""background:{Parchment};border-radius:10px;overflow:hidden;max-width:560px;width:100%;"">
        <tr><td align=""center"" style=""padding:22px 28px 12px;border-bottom:3px double {WoodLight};"">
          {ArkMark}
          <div style=""font-family:Georgia,serif;font-size:20px;font-weight:bold;letter-spacing:2px;color:{Wood};margin-top:4px;"">{Brand}</div>
        </td></tr>
        <tr><td style=""padding:28px;line-height:1.6;font-size:15px;"">
          <h2 style=""margin:0 0 12px 0;font-size:24px;text-align:center;font-family:Georgia,serif;"">{E(heading)}</h2>
          <p style=""margin:0 0 10px 0;text-align:center;"">{introHtml}</p>
          {bodyHtml}
          {button}
        </td></tr>
        <tr><td align=""center"" style=""padding:12px 28px 18px;border-top:1px dashed {WoodLight};font-size:12px;color:#5B3A22;"">Bu məktub {Brand} sistemi tərəfindən avtomatik göndərilib. Cavab yazmağa ehtiyac yoxdur.</td></tr>
      </table>
    </td></tr>
  </table>
</body>
</html>";
        }

        private static string ReasonParagraph(string label, string? reason) =>
            string.IsNullOrWhiteSpace(reason)
                ? string.Empty
                : $@"<p style=""margin:0;text-align:center;""><b>{E(label)}:</b> {E(reason)}</p>";

        private static string ParticipantsText(IReadOnlyList<string> participants)
        {
            var shown = participants.Take(MaxParticipantsShown).Select(E);
            var text = $"{participants.Count} nəfər: {string.Join(", ", shown)}";
            if (participants.Count > MaxParticipantsShown)
                text += $" və daha {participants.Count - MaxParticipantsShown} nəfər";
            return text;
        }

        private static string BookingTicket(BookingEmailInfo b, string label = "BRON BİLETİ", BookingEmailInfo? compareWith = null, bool muted = false)
        {
            var nameColor = muted ? "#7A5A3A" : "#D9C7A3";
            var valueColor = muted ? InkBrown : Parchment;
            var background = muted ? "#E3D3AE" : Wood;
            var accent = muted ? WoodLight : Lantern;

            string Row(string name, string valueHtml, bool changed = false)
            {
                if (changed && compareWith != null)
                {
                    valueHtml = muted
                        ? $@"<span style=""text-decoration:line-through;"">{valueHtml}</span>"
                        : $@"<span style=""color:{Lantern};font-weight:bold;"">{valueHtml}</span> <span style=""font-size:11px;color:{Lantern};"">(dəyişdi)</span>";
                }

                return $@"<tr><td style=""color:{nameColor};width:95px;vertical-align:top;"">{name}</td><td style=""color:{valueColor};"">{valueHtml}</td></tr>";
            }

            bool Differs(Func<BookingEmailInfo, string?> pick) => compareWith != null && pick(b) != pick(compareWith);

            string PriceText(BookingEmailInfo x) =>
                x.Price?.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;

            string ParticipantsKey(BookingEmailInfo x) => string.Join("|", x.Participants ?? Array.Empty<string>());

            var rows = (string.IsNullOrWhiteSpace(b.Code) ? string.Empty : Row("Bron №", $"<b>{E(b.Code)}</b>"))
                     + Row("Otaq", $"<b>{E(b.RoomName)}</b>", Differs(x => x.RoomName))
                     + Row("Tarix", E(b.DateText), Differs(x => x.DateText))
                     + Row("Saat", E(b.TimeText), Differs(x => x.TimeText));

            if (!string.IsNullOrWhiteSpace(b.Title))
                rows += Row("Mövzu", E(b.Title), Differs(x => x.Title));

            if (b.Participants is { Count: > 0 })
                rows += Row("İştirakçılar", ParticipantsText(b.Participants), Differs(ParticipantsKey));

            if (b.Price.HasValue)
                rows += Row("Qiymət", $"{E(PriceText(b))} ₼", Differs(PriceText));

            return $@"<div style=""background:{background};border-radius:6px;border-left:6px solid {accent};padding:16px 20px;margin:16px 0;"">
  <div style=""font-family:Georgia,serif;font-size:11px;font-weight:bold;letter-spacing:2px;color:{accent};margin-bottom:6px;"">{label}</div>
  <table role=""presentation"" width=""100%"" cellpadding=""4"" cellspacing=""0"" style=""font-size:14px;border-collapse:collapse;"">{rows}</table>
</div>";
        }

        // 1. Qeydiyyat təsdiqi
        public static EmailMessage RegistrationConfirmation(string to, string name, string confirmUrl) =>
            new(to, $"{Brand} — qeydiyyatı təsdiqləyin",
                Layout("Qeydiyyatı təsdiqləyin",
                    $"Salam, {E(name)}! Gəmiyə qalxmağınıza bir addım qalıb.",
                    @"<p style=""text-align:center;margin:0;"">Hesabınız yalnız aşağıdakı düyməyə kliklədikdən sonra yaradılacaq. Link <b>24 saat</b> ərzində etibarlıdır. Əgər qeydiyyatdan keçməmisinizsə, bu məktubu nəzərə almayın.</p>",
                    "Qeydiyyatı təsdiqlə", confirmUrl));

        // 2. Bron sorğusu qəbul edildi
        public static EmailMessage BookingRequestReceived(string to, string name, BookingEmailInfo b) =>
            new(to, $"{Brand} — bron sorğunuz qəbul edildi",
                Layout("Bron sorğunuz qəbul edildi",
                    $"Salam, {E(name)}! Sorğunuz kapitana (adminə) çatdı, qərar gözlənilir. Qərar verildikdə sizə email göndəriləcək.",
                    BookingTicket(b)));

        // 2a. Admin təsdiqlədi: ödəniş linki (müddətli)
        public static EmailMessage PaymentRequest(string to, string name, BookingEmailInfo b, int minutes, string payUrl) =>
            new(to, $"{Brand} — sorğunuz təsdiqləndi, ödəniş gözlənilir",
                Layout("Sorğunuz təsdiqləndi, ödəniş gözlənilir",
                    $"Salam, {E(name)}! Otaq <b>{minutes} dəqiqəlik</b> sizin üçün ayrılıb. Bron yalnız ödənişdən sonra qüvvəyə minir. Bu müddətdə ödəniş edilməsə, link ləğv olunur, otaq azad edilir və bron avtomatik ləğv edilir.",
                    BookingTicket(b),
                    "Ödənişə keç", payUrl));

        // 2b. Ödəniş qəbul edildi, bron təsdiqləndi (istifadəçiyə)
        public static EmailMessage PaymentConfirmed(string to, string name, BookingEmailInfo b, decimal amount) =>
            new(to, $"{Brand} — ödəniş qəbul edildi, bron təsdiqləndi",
                Layout("Ödəniş qəbul edildi, bron təsdiqləndi",
                    $"Salam, {E(name)}! <b>{amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} ₼</b> ödənişiniz alındı. Tufan başladı, gəmidə yeriniz hazırdır.",
                    BookingTicket(b)));

        // 2b-2. Coworking abunəliyi tezliklə bitir (yeniləmə xatırlatması)
        public static EmailMessage CoworkingSubscriptionEnding(string to, string name, BookingEmailInfo b, string lastDayText, string renewUrl) =>
            new(to, $"{Brand} — coworking abunəliyiniz tezliklə bitir",
                Layout("Abunəliyiniz tezliklə bitir",
                    $"Salam, {E(name)}! Coworking abunəliyiniz <b>{E(lastDayText)}</b> tarixində bitir. Giriş kəsilməsin deyə abunəliyi indi yeniləyə bilərsiniz; yeni müddət cari abunəliyin bitdiyi gündən başlayır.",
                    BookingTicket(b, "ABUNƏLİK"),
                    "Abunəliyi yenilə", renewUrl));

        // 2b-1. Coworking abunəliyi aktivləşdi: QR kod
        public static EmailMessage CoworkingSubscriptionActive(
            string to, string name, BookingEmailInfo b, decimal amount, string qrImageUrl, string qrPageUrl)
        {
            var sum = amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

            string Row(string label, string valueHtml) =>
                $@"<tr><td style=""color:#D9C7A3;width:95px;vertical-align:top;"">{label}</td><td style=""color:{Parchment};"">{valueHtml}</td></tr>";

            var rows = (string.IsNullOrWhiteSpace(b.Code) ? string.Empty : Row("Abunəlik №", $"<b>{E(b.Code)}</b>"))
                     + Row("Məkan", $"<b>{E(b.RoomName)}</b>")
                     + Row("Plan", E(b.Title ?? "Coworking abunəliyi"))
                     + Row("Müddət", E(b.DateText))
                     + Row("Ödəniş", $"{sum} ₼");

            var ticket = $@"<div style=""background:{Wood};border-radius:6px;border-left:6px solid {Lantern};padding:16px 20px;margin:16px 0;"">
  <div style=""font-family:Georgia,serif;font-size:11px;font-weight:bold;letter-spacing:2px;color:{Lantern};margin-bottom:6px;"">ABUNƏLİK BİLETİ</div>
  <table role=""presentation"" width=""100%"" cellpadding=""4"" cellspacing=""0"" style=""font-size:14px;border-collapse:collapse;"">{rows}</table>
</div>";

            var qr = $@"<div style=""text-align:center;margin:18px 0 4px;"">
  <img src=""{E(qrImageUrl)}"" width=""200"" height=""200"" alt=""Giriş QR kodu"" style=""border:8px solid #FFFFFF;background:#FFFFFF;"" />
  <p style=""font-size:12px;margin:8px 0 0;"">QR görünmürsə, <a href=""{E(qrPageUrl)}"">saytda açın</a>.</p>
</div>";

            return new(to, $"{Brand} — coworking abunəliyiniz aktivdir",
                Layout("Abunəliyiniz aktivdir",
                    $"Salam, {E(name)}! <b>{sum} ₼</b> ödənişiniz alındı. Girişdə aşağıdakı QR kodu göstərin. Kod abunəlik bitənə qədər etibarlıdır.",
                    ticket + qr,
                    "QR kodu aç", qrPageUrl));
        }

        // 2c. Adminə: ödəniş alındı
        public static EmailMessage PaymentReceivedForAdmin(string to, string organiserName, BookingEmailInfo b, decimal amount, string? adminUrl = null) =>
            new(to, $"{Brand} — ödəniş alındı, bron təsdiqləndi",
                Layout("Ödəniş alındı",
                    $"<b>{E(organiserName)}</b> <b>{amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} ₼</b> ödədi, bron təsdiqləndi.",
                    BookingTicket(b, "BRON MƏLUMATI"),
                    adminUrl is null ? null : "Bronlara bax", adminUrl));

        // 2d. Ödəniş müddəti bitdi (istifadəçiyə)
        public static EmailMessage PaymentExpired(string to, string name, BookingEmailInfo b) =>
            new(to, $"{Brand} — ödəniş müddəti bitdi, bron ləğv edildi",
                Layout("Ödəniş müddəti bitdi",
                    $"Salam, {E(name)}! Ödəniş vaxtında edilmədiyi üçün bron ləğv edildi və otaq azad olundu. İstəsəniz, yenidən sorğu göndərə bilərsiniz.",
                    BookingTicket(b, "BRON MƏLUMATI")));

        // 2e. Adminə: ödəniş müddəti bitdi
        public static EmailMessage PaymentExpiredForAdmin(string to, string organiserName, BookingEmailInfo b) =>
            new(to, $"{Brand} — ödəniş edilmədi, bron ləğv olundu",
                Layout("Ödəniş edilmədi",
                    $"<b>{E(organiserName)}</b> təsdiqlənmiş bron üçün vaxtında ödəniş etmədi. Bron ləğv edildi, otaq azaddır.",
                    BookingTicket(b, "BRON MƏLUMATI")));

        // 5a. Ödənişin aqibəti: geri qaytarıldı / qaytarılmır / emal olunur
        public static EmailMessage PaymentRefund(string to, string name, BookingEmailInfo b, decimal amount, string state)
        {
            var sum = amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            var (heading, intro) = state switch
            {
                "refunded" => ("Ödənişiniz geri qaytarılır",
                    $"Salam, {E(name)}! <b>{sum} ₼</b> məbləğ ödəniş etdiyiniz üsulla geri qaytarılır."),
                "forfeited" => ("Ödəniş geri qaytarılmır",
                    $"Salam, {E(name)}! Bron başlamasına az qaldığı üçün <b>{sum} ₼</b> ödəniş geri qaytarılmır."),
                _ => ("Geri ödəniş emal olunur",
                    $"Salam, {E(name)}! <b>{sum} ₼</b> məbləğin geri qaytarılması gecikir. Administrator bunu əl ilə həll edəcək, narahat olmayın."),
            };

            return new(to, $"{Brand} — {heading.ToLowerInvariant()}",
                Layout(heading, intro, BookingTicket(b, "BRON MƏLUMATI")));
        }

        // 3. Bron təsdiqləndi
        public static EmailMessage BookingApproved(string to, string name, BookingEmailInfo b) =>
            new(to, $"{Brand} — bronunuz təsdiqləndi",
                Layout("Bronunuz təsdiqləndi",
                    $"Salam, {E(name)}! Tufan başladı, gəmidə yeriniz hazırdır.",
                    BookingTicket(b)));

        // 4. Bron rədd edildi
        public static EmailMessage BookingRejected(string to, string name, BookingEmailInfo b, string reason) =>
            new(to, $"{Brand} — bron sorğunuz rədd edildi",
                Layout("Bron sorğunuz rədd edildi",
                    $"Salam, {E(name)}! Təəssüf ki, bu sorğunuz təsdiqlənmədi.",
                    BookingTicket(b, "BRON MƏLUMATI") +
                    $@"<p style=""margin:0;text-align:center;""><b>Səbəb:</b> {E(reason)}</p>"));

        // 5. Bron ləğv edildi
        public static EmailMessage BookingCancelled(string to, string name, BookingEmailInfo b, string? reason = null) =>
            new(to, $"{Brand} — bron ləğv edildi",
                Layout("Bron ləğv edildi",
                    $"Salam, {E(name)}! Aşağıdakı bron ləğv edildi.",
                    BookingTicket(b, "BRON MƏLUMATI") + ReasonParagraph("Ləğv səbəbi", reason)));

        // 6. Admin istifadəçi üçün bron yaratdı
        public static EmailMessage BookingCreatedByAdmin(string to, string name, BookingEmailInfo b) =>
            new(to, $"{Brand} — sizin üçün bron yaradıldı",
                Layout("Sizin üçün bron yaradıldı",
                    $"Salam, {E(name)}! Gəmidə sizin üçün yer ayrıldı. Administrator bronu yaratdı və o təsdiqlənmiş statusdadır.",
                    BookingTicket(b)));

        // 6a. Bron dəyişdirildi (istifadəçiyə): istifadəçi özü və ya admin dəyişəndə
        public static EmailMessage BookingUpdated(string to, string name, BookingEmailInfo b, bool editedByAdmin, bool awaitingApproval, BookingEmailInfo? previous = null)
        {
            var intro = editedByAdmin
                ? $"Salam, {E(name)}! Administrator bronunuzda dəyişiklik etdi."
                : $"Salam, {E(name)}! Bron sorğunuzdakı dəyişikliklər qəbul edildi.";

            var note = awaitingApproval
                ? "Sorğunuz hələ admin təsdiqini gözləyir. Qərar verildikdə sizə email göndəriləcək."
                : "Bronunuz təsdiqlənmiş statusda qalır.";

            return new(to, $"{Brand} — bronunuz dəyişdirildi",
                Layout("Bronunuz dəyişdirildi", intro,
                    (previous is null
                        ? BookingTicket(b, "YENİLƏNMİŞ BRON")
                        : BookingTicket(previous, "ƏVVƏLKİ BRON", b, muted: true) + BookingTicket(b, "YENİ BRON", previous)) +
                    $@"<p style=""margin:0;text-align:center;"">{note}</p>"));
        }

        // 7. Adminə: yeni bron sorğusu
        public static EmailMessage NewBookingRequestForAdmin(string to, string organiserName, BookingEmailInfo b, string? adminUrl = null) =>
            new(to, $"{Brand} — yeni bron sorğusu",
                Layout("Yeni bron sorğusu",
                    $"Göyərtəyə yeni sorğu gəlib: <b>{E(organiserName)}</b> təsdiqinizi gözləyir.",
                    BookingTicket(b, "SORĞU MƏLUMATI"),
                    adminUrl is null ? null : "Sorğulara bax", adminUrl));

        // Adminə: əlaqə formasından gələn mesaj
        public static EmailMessage ContactMessageForAdmin(string to, string senderName, string senderEmail, string topic, string message) =>
            new(to, $"{Brand} — yeni mesaj: {topic}",
                Layout("Yeni mesaj",
                    $"<b>{E(senderName)}</b> əlaqə formasından yazdı.",
                    $@"<p style=""margin:0 0 6px;""><b>Göndərən:</b> {E(senderName)} &lt;{E(senderEmail)}&gt;</p>
<p style=""margin:0 0 6px;""><b>Mövzu:</b> {E(topic)}</p>
<div style=""margin:12px 0 0;padding:14px 16px;background:#FBF6EA;border-left:4px solid {Lantern};border-radius:4px;white-space:pre-wrap;"">{E(message)}</div>
<p style=""margin:14px 0 0;font-size:13px;color:#5B3A22;text-align:center;"">Cavab vermək üçün göndərənin e-poçtuna yazın: {E(senderEmail)}</p>"));

        // 7a. Adminə: istifadəçi bronunu ləğv etdi
        public static EmailMessage BookingCancelledForAdmin(string to, string organiserName, BookingEmailInfo b) =>
            new(to, $"{Brand} — bron ləğv edildi",
                Layout("Bron ləğv edildi",
                    $"<b>{E(organiserName)}</b> bronunu ləğv etdi. Otaq həmin vaxt üçün yenidən boşdur.",
                    BookingTicket(b, "BRON MƏLUMATI")));

        // 7b. Adminə: istifadəçi bronunu dəyişdi, təsdiq gözlənilir
        public static EmailMessage BookingChangeRequestForAdmin(string to, string organiserName, BookingEmailInfo b, BookingEmailInfo? previous = null, string? adminUrl = null) =>
            new(to, $"{Brand} — bron dəyişikliyi təsdiq gözləyir",
                Layout("Bron dəyişikliyi gözləyir",
                    $"<b>{E(organiserName)}</b> bronunda dəyişiklik etdi və təsdiqinizi gözləyir. Köhnə vaxt azad sayılır.",
                    previous is null
                        ? BookingTicket(b, "YENİLƏNMİŞ SORĞU")
                        : BookingTicket(previous, "ƏVVƏLKİ BRON", b, muted: true) + BookingTicket(b, "YENİ BRON", previous),
                    adminUrl is null ? null : "Sorğulara bax", adminUrl));

        // Ödənilmiş bronun vaxt/otaq dəyişikliyi axını üçün ümumi şablon (sorğu, əlavə ödəniş, təsdiq).
        // introHtml və noteHtml çağıran tərəfdə HTML-təhlükəsiz verilməlidir.
        public static EmailMessage BookingChangeNotice(
            string to, string subject, string heading, string introHtml,
            BookingEmailInfo? previous, BookingEmailInfo current,
            string? noteHtml = null, string? buttonText = null, string? buttonUrl = null) =>
            new(to, $"{Brand} — {subject}",
                Layout(heading, introHtml,
                    (previous is null
                        ? BookingTicket(current, "BRON")
                        : BookingTicket(previous, "ƏVVƏLKİ BRON", current, muted: true) + BookingTicket(current, "YENİ BRON", previous)) +
                    (string.IsNullOrWhiteSpace(noteHtml) ? string.Empty : $@"<p style=""margin:0;text-align:center;"">{noteHtml}</p>"),
                    buttonText, buttonUrl));

        public static EmailMessage BookingsCancelledSummary(string to, string name, IReadOnlyList<BookingEmailInfo> bookings, string? reason = null)
        {
            const int maxShown = 10;
            var tickets = string.Concat(bookings.Take(maxShown).Select(b => BookingTicket(b, "LƏĞV EDİLƏN BRON")));
            if (bookings.Count > maxShown)
                tickets += $@"<p style=""margin:0;text-align:center;"">və daha {bookings.Count - maxShown} bron</p>";

            return new(to, $"{Brand} — gələcək bronlarınız ləğv edildi",
                Layout("Bronlarınız ləğv edildi",
                    $"Salam, {E(name)}! Administrator gələcək bronlarınızı ləğv etdi. Ləğv edilən bronların sayı: <b>{bookings.Count}</b>.",
                    tickets + ReasonParagraph("Ləğv səbəbi", reason)));
        }

        // 8. Parol dəyişdirildi
        public static EmailMessage PasswordChanged(string to, string name) =>
            new(to, $"{Brand} — parolunuz dəyişdirildi",
                Layout("Parolunuz dəyişdirildi",
                    $"Salam, {E(name)}! Hesabınızın parolu dəyişdirildi.",
                    @"<p style=""text-align:center;margin:0;"">Bunu siz etməmisinizsə, dərhal administrasiya ilə əlaqə saxlayın.</p>"));

        // 9a. Parolun bərpası (link, bir dəfəlik)
        public static EmailMessage PasswordReset(string to, string name, string resetUrl, int minutes) =>
            new(to, $"{Brand} — parolun bərpası",
                Layout("Parolu bərpa edin",
                    $"Salam, {E(name)}! Hesabınız üçün parolun sıfırlanması sorğusu aldıq.",
                    $@"<p style=""text-align:center;margin:0;"">Yeni parol təyin etmək üçün aşağıdakı düyməyə klikləyin. Link <b>{minutes} dəqiqə</b> ərzində etibarlıdır və yalnız bir dəfə işləyir. Bu sorğunu siz göndərməmisinizsə, məktubu nəzərə almayın, parolunuz dəyişməyəcək.</p>",
                    "Yeni parol təyin et", resetUrl));

        // 10. Tədbir biletləri (ödənişdən sonra, QR ilə)
        public static EmailMessage EventTicketsPurchased(
            string to, string name, EventEmailInfo e, IReadOnlyList<EventTicketEmailLine> tickets, decimal amount, string ticketsUrl)
        {
            var sum = amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

            var blocks = string.Concat(tickets.Select(t => $@"<div style=""background:{Wood};border-radius:6px;border-left:6px solid {Lantern};padding:16px 20px;margin:16px 0;"">
  <div style=""font-family:Georgia,serif;font-size:11px;font-weight:bold;letter-spacing:2px;color:{Lantern};margin-bottom:6px;"">TƏDBİR BİLETİ · {E(t.Category).ToUpperInvariant()}</div>
  <table role=""presentation"" width=""100%"" cellpadding=""4"" cellspacing=""0"" style=""font-size:14px;border-collapse:collapse;"">
    <tr><td style=""color:#D9C7A3;width:95px;vertical-align:top;"">Tədbir</td><td style=""color:{Parchment};""><b>{E(e.Title)}</b> ({E(e.Code)})</td></tr>
    <tr><td style=""color:#D9C7A3;vertical-align:top;"">Tarix</td><td style=""color:{Parchment};"">{E(e.DateText)}</td></tr>
    <tr><td style=""color:#D9C7A3;vertical-align:top;"">Saat</td><td style=""color:{Parchment};"">{E(e.TimeText)}</td></tr>
    <tr><td style=""color:#D9C7A3;vertical-align:top;"">Zal</td><td style=""color:{Parchment};"">{E(e.HallName)}</td></tr>
    <tr><td style=""color:#D9C7A3;vertical-align:top;"">Yer</td><td style=""color:{Parchment};""><b>{E(t.SeatLabel)}</b></td></tr>
    <tr><td style=""color:#D9C7A3;vertical-align:top;"">Ad, soyad</td><td style=""color:{Parchment};"">{E(t.HolderName)}</td></tr>
    <tr><td style=""color:#D9C7A3;vertical-align:top;"">Bilet №</td><td style=""color:{Parchment};"">{E(t.TicketNo)}</td></tr>
  </table>
</div>
<div style=""text-align:center;margin:0 0 18px;"">
  <img src=""{E(t.QrImageUrl)}"" width=""180"" height=""180"" alt=""Giriş QR kodu"" style=""border:8px solid #FFFFFF;background:#FFFFFF;"" />
  <p style=""font-size:12px;margin:8px 0 0;"">QR görünmürsə, <a href=""{E(t.QrPageUrl)}"">saytda açın</a>.</p>
</div>"));

            var note = $@"<p style=""margin:0;text-align:center;font-size:13px;color:#5B3A22;"">Alınmış bilet ləğv edilmir və geri qaytarılmır. Tədbir ləğv olunarsa, ödəniş avtomatik qaytarılır. Hər QR kod yalnız bir dəfə keçir.</p>";

            return new(to, $"{Brand} — biletləriniz: {e.Title}",
                Layout("Biletləriniz hazırdır",
                    $"Salam, {E(name)}! <b>{sum} ₼</b> ödənişiniz alındı. Girişdə QR kodu göstərin.",
                    blocks + note,
                    "Biletlərim", ticketsUrl));
        }

        // 10b. Tədbir ləğv olundu, pul qaytarıldı
        public static EmailMessage EventCancelledRefund(string to, string name, EventEmailInfo e, decimal amount, string? reason)
        {
            var sum = amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            var info = $@"<div style=""background:#E3D3AE;border-radius:6px;border-left:6px solid {WoodLight};padding:16px 20px;margin:16px 0;"">
  <div style=""font-family:Georgia,serif;font-size:11px;font-weight:bold;letter-spacing:2px;color:{WoodLight};margin-bottom:6px;"">LƏĞV EDİLƏN TƏDBİR</div>
  <table role=""presentation"" width=""100%"" cellpadding=""4"" cellspacing=""0"" style=""font-size:14px;border-collapse:collapse;"">
    <tr><td style=""color:#7A5A3A;width:95px;vertical-align:top;"">Tədbir</td><td><b>{E(e.Title)}</b> ({E(e.Code)})</td></tr>
    <tr><td style=""color:#7A5A3A;vertical-align:top;"">Tarix</td><td>{E(e.DateText)}, {E(e.TimeText)}</td></tr>
    <tr><td style=""color:#7A5A3A;vertical-align:top;"">Zal</td><td>{E(e.HallName)}</td></tr>
    <tr><td style=""color:#7A5A3A;vertical-align:top;"">Qaytarılan</td><td><b>{sum} ₼</b></td></tr>
  </table>
</div>";

            return new(to, $"{Brand} — tədbir ləğv edildi: {e.Title}",
                Layout("Tədbir ləğv edildi",
                    $"Salam, {E(name)}! Təəssüf ki, aşağıdakı tədbir ləğv olundu. Biletlərin dəyəri tam qaytarılır.",
                    info + ReasonParagraph("Səbəb", reason)));
        }

        // 9. Test
        public static EmailMessage Test(string to) =>
            new(to, $"{Brand} — test məktubu",
                Layout("Test məktubu", "Email göndərmə sistemi düzgün işləyir."));
    }
}
