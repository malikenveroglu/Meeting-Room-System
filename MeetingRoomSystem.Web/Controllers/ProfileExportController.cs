using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities;
using MeetingRoomSystem.Web.Utilities.Enums;
using MeetingRoomSystem.Web.Utilities.Export;
using MeetingRoomSystem.Web.Utilities.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomSystem.Web.Controllers
{
    [Authorize]
    [Route("Profile/Export")]
    public class ProfileExportController : Controller
    {
        private const int ApiPageSize = 100;
        private const int MaxRows = 5_000;

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly IHttpClientFactory _httpClientFactory;

        public ProfileExportController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        private static string Money(decimal v) =>
            v.ToString("#,##0.00", System.Globalization.CultureInfo.InvariantCulture) + " AZN";

        [HttpGet("Bookings")]
        public async Task<IActionResult> Bookings(
            BookingStatus? status, DateTime? dateFrom, DateTime? dateTo, string? search, string format = "xlsx")
        {
            var parts = new List<string>();
            if (status.HasValue) parts.Add($"status={status.Value}");
            if (dateFrom.HasValue) parts.Add($"dateFrom={dateFrom.Value:yyyy-MM-dd}");
            if (dateTo.HasValue) parts.Add($"dateTo={dateTo.Value:yyyy-MM-dd}");
            if (!string.IsNullOrWhiteSpace(search)) parts.Add($"search={Uri.EscapeDataString(search.Trim())}");

            var (items, truncated, ok) = await LoadBookingsAsync(parts);
            if (!ok) return Failed("Bronlar");

            var table = new ReportTable { Title = "Bronlarım", GeneratedAt = BakuTime.Now };
            if (status.HasValue) table.Filters.Add(("Status", status.Value.Label()));
            if (dateFrom.HasValue) table.Filters.Add(("Tarixdən", dateFrom.Value.ToString("dd.MM.yyyy")));
            if (dateTo.HasValue) table.Filters.Add(("Tarixədək", dateTo.Value.ToString("dd.MM.yyyy")));
            if (!string.IsNullOrWhiteSpace(search)) table.Filters.Add(("Axtarış", search.Trim()));

            AddBookingColumns(table, withTitleAsPlan: false);
            foreach (var b in items) table.Rows.Add(BookingRow(b, withTitleAsPlan: false));

            var confirmed = items.Where(b => b.Status == BookingStatus.Confirmed).ToList();
            table.Summary.Add(("Bron sayı", items.Count.ToString()));
            table.Summary.Add(("Təsdiqlənmiş", confirmed.Count.ToString()));
            table.Summary.Add(("Təsdiqlənmişlərin məbləği", Money(confirmed.Sum(b => b.TotalPrice))));

            if (truncated) table.Note = $"Nəticə çox böyükdür, yalnız ilk {MaxRows:N0} sətir ixrac olundu. Filtrləri daraldın.";

            return BuildFile(table, format, "bronlarim");
        }

        [HttpGet("Subscriptions")]
        public async Task<IActionResult> Subscriptions(string format = "xlsx")
        {
            var (all, truncated, ok) = await LoadBookingsAsync(
                new List<string> { "search=" + Uri.EscapeDataString(BookingDisplay.CoworkingTitlePrefix) });
            if (!ok) return Failed("Abunəliklər");

            var items = all.Where(BookingDisplay.IsCoworkingSubscription).OrderByDescending(b => b.StartTime).ToList();

            var table = new ReportTable { Title = "Coworking abunəliklərim", GeneratedAt = BakuTime.Now };
            AddBookingColumns(table, withTitleAsPlan: true);
            foreach (var b in items) table.Rows.Add(BookingRow(b, withTitleAsPlan: true));

            table.Summary.Add(("Abunəlik sayı", items.Count.ToString()));
            table.Summary.Add(("Təsdiqlənmiş", items.Count(b => b.Status == BookingStatus.Confirmed).ToString()));

            if (truncated) table.Note = $"Nəticə çox böyükdür, yalnız ilk {MaxRows:N0} sətir ixrac olundu.";

            return BuildFile(table, format, "abunelikler");
        }

        [HttpGet("Payments")]
        public async Task<IActionResult> Payments(
            PaymentState? status, DateTime? dateFrom, DateTime? dateTo, string format = "xlsx")
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var parts = new List<string>();
            if (status.HasValue) parts.Add($"status={status.Value}");
            if (dateFrom.HasValue) parts.Add($"dateFrom={dateFrom.Value:yyyy-MM-dd}");
            if (dateTo.HasValue) parts.Add($"dateTo={dateTo.Value:yyyy-MM-dd}");

            var items = new List<PaymentListItemDto>();
            MyPaymentsDto? first = null;
            var truncated = false;

            for (var page = 1; ; page++)
            {
                var url = "api/payments/my?" + string.Join("&", parts.Append($"page={page}").Append($"pageSize={ApiPageSize}"));
                var response = await client.GetAsync(url);
                if (!response.IsSuccessStatusCode) return Failed("Ödənişlər");

                var result = await response.Content.ReadFromJsonAsync<MyPaymentsDto>(JsonOptions);
                if (result == null || result.Items.Count == 0) break;

                first ??= result;
                items.AddRange(result.Items);

                if (items.Count >= MaxRows)
                {
                    truncated = result.Items.Count == ApiPageSize;
                    items = items.Take(MaxRows).ToList();
                    break;
                }
                if (result.Items.Count < ApiPageSize) break;
            }

            var table = new ReportTable { Title = "Ödənişlərim", GeneratedAt = BakuTime.Now };
            if (status.HasValue) table.Filters.Add(("Status", status.Value.Label()));
            if (dateFrom.HasValue) table.Filters.Add(("Tarixdən", dateFrom.Value.ToString("dd.MM.yyyy")));
            if (dateTo.HasValue) table.Filters.Add(("Tarixədək", dateTo.Value.ToString("dd.MM.yyyy")));

            table.Columns.Add(new ReportColumn("Əməliyyat tarixi", ColumnKind.DateTime, 1.4f));
            table.Columns.Add(new ReportColumn("Bron", ColumnKind.Text, 2f));
            table.Columns.Add(new ReportColumn("Otaq", ColumnKind.Text, 1.4f));
            table.Columns.Add(new ReportColumn("Bronun vaxtı", ColumnKind.DateTime, 1.4f));
            table.Columns.Add(new ReportColumn("Məbləğ (AZN)", ColumnKind.Money, 1.1f));
            table.Columns.Add(new ReportColumn("Status", ColumnKind.Text, 1.2f));
            table.Columns.Add(new ReportColumn("Qaytarılan (AZN)", ColumnKind.Money, 1.2f));
            table.Columns.Add(new ReportColumn("Qeyd", ColumnKind.Text, 1.8f));

            foreach (var p in items)
            {
                var refunded = p.Status == PaymentState.Refunded ? (p.RefundedAmount ?? p.Amount) : (decimal?)null;
                var reason = p.Status is PaymentState.Failed or PaymentState.RefundFailed ? p.FailureReason : null;
                table.Rows.Add(new object?[]
                {
                    BookingDisplay.UtcToBaku(p.CreatedAt),
                    p.BookingTitle,
                    p.RoomName,
                    p.BookingStartTime,
                    p.Amount,
                    p.Status.Label(),
                    refunded,
                    reason,
                });
            }

            // Kartlardakı rəqəmlər: ümumi ödənilən − geri qaytarılan = net.
            if (first != null)
            {
                table.Summary.Add(("Ümumi ödənilən", Money(first.TotalCharged)));
                table.Summary.Add(("Geri qaytarılan", Money(first.TotalRefunded)));
                table.Summary.Add(("Net ödənilən", Money(first.TotalNet)));
                table.Summary.Add(("Əməliyyat sayı", first.OperationCount.ToString()));
            }

            if (truncated) table.Note = $"Nəticə çox böyükdür, yalnız ilk {MaxRows:N0} sətir ixrac olundu. Filtrləri daraldın.";

            return BuildFile(table, format, "odenislerim");
        }

        private static void AddBookingColumns(ReportTable table, bool withTitleAsPlan)
        {
            table.Columns.Add(new ReportColumn("Bron №", ColumnKind.Text, 0.8f));
            table.Columns.Add(new ReportColumn(withTitleAsPlan ? "Plan" : "Görüş", ColumnKind.Text, 2f));
            if (!withTitleAsPlan) table.Columns.Add(new ReportColumn("Otaq", ColumnKind.Text, 1.4f));
            table.Columns.Add(new ReportColumn("Başlama", ColumnKind.DateTime, 1.3f));
            table.Columns.Add(new ReportColumn("Bitmə", ColumnKind.DateTime, 1.3f));
            if (!withTitleAsPlan) table.Columns.Add(new ReportColumn("İştirakçı", ColumnKind.Integer, 0.8f));
            table.Columns.Add(new ReportColumn("Növ", ColumnKind.Text, 0.9f));
            table.Columns.Add(new ReportColumn("Status", ColumnKind.Text, 1.2f));
            table.Columns.Add(new ReportColumn("Ödəniş", ColumnKind.Text, 1.2f));
            table.Columns.Add(new ReportColumn("Məbləğ (AZN)", ColumnKind.Money, 1.1f));
        }

        private static object?[] BookingRow(BookingDto b, bool withTitleAsPlan)
        {
            var end = b.Type == BookingType.Monthly ? b.EndTime.AddDays(-1) : b.EndTime;
            var pay = (b.PaymentStatus ?? BookingPaymentStatus.NotRequired).Label();
            var type = b.Type == BookingType.Monthly ? "Aylıq" : "Saatlıq";

            return withTitleAsPlan
                ? new object?[]
                {
                    b.Code ?? b.Id.ToString(),
                    b.Title.Replace(BookingDisplay.CoworkingTitlePrefix, "").TrimStart(' ', '·'),
                    b.StartTime, end, type, b.Status.Label(), pay, b.TotalPrice,
                }
                : new object?[]
                {
                    b.Code ?? b.Id.ToString(), b.Title, b.RoomName, b.StartTime, end,
                    b.Participants?.Count ?? 0, type, b.Status.Label(), pay, b.TotalPrice,
                };
        }

        private async Task<(List<BookingDto> Items, bool Truncated, bool Ok)> LoadBookingsAsync(List<string> parts)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var items = new List<BookingDto>();
            var truncated = false;

            for (var page = 1; ; page++)
            {
                var url = "api/bookings/my?" + string.Join("&", parts.Append($"page={page}").Append($"pageSize={ApiPageSize}"));
                var response = await client.GetAsync(url);
                if (!response.IsSuccessStatusCode) return (items, false, false);

                var result = await response.Content.ReadFromJsonAsync<PagedResultDto<BookingDto>>(JsonOptions);
                if (result == null || result.Items.Count == 0) break;

                items.AddRange(result.Items);

                if (items.Count >= MaxRows)
                {
                    truncated = result.Items.Count == ApiPageSize;
                    items = items.Take(MaxRows).ToList();
                    break;
                }
                if (result.Items.Count < ApiPageSize) break;
            }

            return (items, truncated, true);
        }

        private IActionResult BuildFile(ReportTable table, string format, string baseName)
        {
            var (bytes, contentType, ext) = ReportExporter.Build(table, format);
            return File(bytes, contentType, $"{baseName}_{BakuTime.Now:yyyy-MM-dd_HHmm}.{ext}");
        }

        private IActionResult Failed(string what)
        {
            TempData["Error"] = $"{what} üzrə hesabat hazırlanarkən xəta baş verdi.";
            var referer = Request.Headers.Referer.ToString();
            if (Uri.TryCreate(referer, UriKind.Absolute, out var uri) && Url.IsLocalUrl(uri.PathAndQuery))
                return LocalRedirect(uri.PathAndQuery);
            return RedirectToAction("Index", "Profile");
        }
    }
}
