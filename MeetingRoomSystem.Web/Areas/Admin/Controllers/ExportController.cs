using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities.Enums;
using MeetingRoomSystem.Web.Utilities.Export;
using MeetingRoomSystem.Web.Utilities.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MeetingRoomSystem.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ExportController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private const int ApiPageSize = 100;
        private const int MaxRows = 10_000;

        private static readonly string[] AzMonths =
        {
            "Yanvar", "Fevral", "Mart", "Aprel", "May", "İyun",
            "İyul", "Avqust", "Sentyabr", "Oktyabr", "Noyabr", "Dekabr"
        };

        public ExportController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        private static TimeZoneInfo Baku => TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku");
        private static DateTime NowBaku => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Baku);

        [HttpGet]
        public async Task<IActionResult> Bookings(
            string scope = "all",
            string format = "xlsx",
            BookingStatus? status = null,
            DateTime? dateFrom = null,
            DateTime? dateTo = null,
            long? roomId = null,
            string? organiserId = null,
            string? search = null)
        {
            scope = (scope ?? "all").ToLowerInvariant();
            var nowBaku = NowBaku;
            var sortAscending = false;
            string scopeTitle;

            switch (scope)
            {
                case "upcoming":
                    status = BookingStatus.Confirmed;
                    var tomorrow = nowBaku.Date.AddDays(1);
                    if (!dateFrom.HasValue || dateFrom.Value.Date < tomorrow)
                        dateFrom = tomorrow;
                    sortAscending = true;
                    scopeTitle = "Gələcək bronlar";
                    break;
                case "cancelled":
                    status = BookingStatus.Cancelled;
                    scopeTitle = "Ləğv edilmiş bronlar";
                    break;
                default:
                    scope = "all";
                    scopeTitle = "Bütün bronlar";
                    break;
            }

            var baseUrl = "api/bookings?";
            var parts = new List<string>();
            if (status.HasValue) parts.Add($"status={status.Value}");
            if (dateFrom.HasValue) parts.Add($"dateFrom={Uri.EscapeDataString(dateFrom.Value.Date.ToString("yyyy-MM-ddTHH:mm:ss"))}");
            if (dateTo.HasValue) parts.Add($"dateTo={Uri.EscapeDataString(dateTo.Value.Date.AddDays(1).AddSeconds(-1).ToString("yyyy-MM-ddTHH:mm:ss"))}");
            if (roomId.HasValue) parts.Add($"roomId={roomId.Value}");
            if (!string.IsNullOrWhiteSpace(organiserId)) parts.Add($"organiserId={Uri.EscapeDataString(organiserId)}");
            if (!string.IsNullOrWhiteSpace(search)) parts.Add($"search={Uri.EscapeDataString(search)}");
            if (sortAscending) parts.Add("sortAscending=true");

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var items = new List<BookingDto>();
            bool truncated = false;

            for (int page = 1; ; page++)
            {
                var url = baseUrl + string.Join("&", parts) + $"&page={page}&pageSize={ApiPageSize}";
                var response = await client.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                {
                    TempData["Error"] = await TryReadErrorAsync(response) ?? "Hesabat hazırlanarkən xəta baş verdi.";
                    return RedirectBack("Index", "Bookings");
                }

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

            var table = new ReportTable { Title = scopeTitle, GeneratedAt = nowBaku };

            if (status.HasValue && scope == "all") table.Filters.Add(("Status", StatusLabel(status.Value.ToString())));
            if (dateFrom.HasValue) table.Filters.Add(("Başlanğıc tarixi", dateFrom.Value.ToString("dd.MM.yyyy")));
            if (dateTo.HasValue) table.Filters.Add(("Son tarix", dateTo.Value.ToString("dd.MM.yyyy")));
            if (roomId.HasValue)
            {
                var roomName = items.FirstOrDefault()?.RoomName;
                table.Filters.Add(("Otaq", roomName ?? $"#{roomId.Value}"));
            }
            if (!string.IsNullOrWhiteSpace(organiserId))
            {
                var orgName = items.FirstOrDefault()?.OrganiserName;
                table.Filters.Add(("Müştəri", orgName ?? organiserId));
            }
            if (!string.IsNullOrWhiteSpace(search)) table.Filters.Add(("Axtarış", search));

            table.Columns.Add(new ReportColumn("Bron №", ColumnKind.Text, 0.8f));
            table.Columns.Add(new ReportColumn("Otaq", ColumnKind.Text, 1.4f));
            table.Columns.Add(new ReportColumn("Müştəri", ColumnKind.Text, 1.6f));
            table.Columns.Add(new ReportColumn("Başlıq", ColumnKind.Text, 2.2f));
            table.Columns.Add(new ReportColumn("Başlama", ColumnKind.DateTime, 1.3f));
            table.Columns.Add(new ReportColumn("Bitmə", ColumnKind.DateTime, 1.3f));
            table.Columns.Add(new ReportColumn("İştirakçı", ColumnKind.Integer, 0.8f));
            table.Columns.Add(new ReportColumn("Növ", ColumnKind.Text, 0.9f));
            table.Columns.Add(new ReportColumn("Status", ColumnKind.Text, 1.0f));
            table.Columns.Add(new ReportColumn("Məbləğ (AZN)", ColumnKind.Money, 1.1f));

            foreach (var b in items)
            {
                table.Rows.Add(new object?[]
                {
                    b.Code ?? b.Id.ToString(),
                    b.RoomName,
                    b.OrganiserName,
                    b.Title,
                    b.StartTime,
                    b.EndTime,
                    b.Participants?.Count ?? 0,
                    TypeLabel(b.Type.ToString()),
                    StatusLabel(b.Status.ToString()),
                    b.TotalPrice
                });
            }

            var confirmed = items.Where(b => b.Status == BookingStatus.Confirmed).ToList();
            var cancelledCount = items.Count(b => b.Status == BookingStatus.Cancelled);
            var revenue = confirmed.Sum(b => b.TotalPrice);

            table.Summary.Add(("Bron sayı", items.Count.ToString()));
            table.Summary.Add(("Təsdiqlənmiş", confirmed.Count.ToString()));
            table.Summary.Add(("Ləğv edilmiş", cancelledCount.ToString()));
            table.Summary.Add(("Gözləyən", items.Count(b => b.Status == BookingStatus.Pending).ToString()));
            table.Summary.Add(("Rədd edilmiş", items.Count(b => b.Status == BookingStatus.Rejected).ToString()));
            table.Summary.Add(("Ödəniş gözləyən", items.Count(b => b.Status == BookingStatus.AwaitingPayment).ToString()));
            table.Summary.Add(("Ödəniş vaxtı bitmiş", items.Count(b => b.Status == BookingStatus.PaymentExpired).ToString()));
            table.Summary.Add(("Gəlir (təsdiqlənmiş)", revenue.ToString("#,##0.00", System.Globalization.CultureInfo.InvariantCulture) + " AZN"));

            var totals = new object?[table.Columns.Count];
            totals[0] = "CƏMİ (təsdiqlənmiş)";
            totals[table.Columns.Count - 1] = revenue;
            table.Totals = totals;

            if (truncated)
                table.Note = $"Diqqət: nəticə çox böyükdür, yalnız ilk {MaxRows:N0} sətir ixrac olundu. Filtrləri daraldın.";

            return BuildFile(table, format, $"bronlar-{scope}");
        }

        [HttpGet]
        public async Task<IActionResult> Revenue(
            DateTime? dateFrom = null,
            DateTime? dateTo = null,
            RevenueGroupBy groupBy = RevenueGroupBy.Day,
            string format = "xlsx")
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var url = $"api/analytics/dashboard?groupBy={groupBy}";
            if (dateFrom.HasValue) url += $"&from={Uri.EscapeDataString(dateFrom.Value.ToString("o"))}";
            if (dateTo.HasValue) url += $"&to={Uri.EscapeDataString(dateTo.Value.ToEndOfDayParam())}";

            var response = await client.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Gəlir hesabatı hazırlanarkən xəta baş verdi.";
                return RedirectBack("Index", "Revenue");
            }

            var dashboard = await response.Content.ReadFromJsonAsync<DashboardSummaryDto>(JsonOptions);
            if (dashboard == null)
            {
                TempData["Error"] = "Gəlir məlumatı tapılmadı.";
                return RedirectBack("Index", "Revenue");
            }

            var inv = System.Globalization.CultureInfo.InvariantCulture;
            var s = dashboard.Summary;
            var table = new ReportTable { Title = "Gəlir hesabatı", GeneratedAt = NowBaku };

            table.Filters.Add(("Qruplaşdırma", GroupByLabel(groupBy)));
            if (dateFrom.HasValue) table.Filters.Add(("Başlanğıc tarixi", dateFrom.Value.ToString("dd.MM.yyyy")));
            if (dateTo.HasValue) table.Filters.Add(("Son tarix", dateTo.Value.ToString("dd.MM.yyyy")));

            var points = dashboard.RevenueTrend?.Points ?? new List<RevenuePointDto>();
            var totalRevenue = dashboard.RevenueTrend?.TotalRevenue ?? s.TotalRevenue;

            table.Summary.Add(("Ümumi gəlir", totalRevenue.ToString("#,##0.00", inv) + " AZN"));
            table.Summary.Add(("Orta bron qiyməti", s.AverageBookingPrice.ToString("#,##0.00", inv) + " AZN"));
            table.Summary.Add(("Təsdiqlənmiş bron", s.ConfirmedCount.ToString()));
            table.Summary.Add(("Dövr sayı", points.Count.ToString()));

            table.Columns.Add(new ReportColumn("Dövr", ColumnKind.Text, 2f));
            table.Columns.Add(new ReportColumn("Bron sayı", ColumnKind.Integer, 1f));
            table.Columns.Add(new ReportColumn("Gəlir (AZN)", ColumnKind.Money, 1.2f));

            foreach (var p in points)
                table.Rows.Add(new object?[] { PeriodLabel(p.PeriodStart, groupBy), p.BookingCount, p.Revenue });

            table.Totals = new object?[] { "CƏMİ", points.Sum(p => p.BookingCount), points.Sum(p => p.Revenue) };

            return BuildFile(table, format, $"gelir-{groupBy.ToString().ToLowerInvariant()}");
        }

        private IActionResult BuildFile(ReportTable table, string format, string baseName)
        {
            var (bytes, contentType, ext) = ReportExporter.Build(table, format);
            var fileName = $"{baseName}_{NowBaku:yyyy-MM-dd_HHmm}.{ext}";
            return File(bytes, contentType, fileName);
        }

        private IActionResult RedirectBack(string fallbackAction, string fallbackController)
        {
            var referer = Request.Headers.Referer.ToString();
            if (!string.IsNullOrEmpty(referer)
                && Uri.TryCreate(referer, UriKind.Absolute, out var uri)
                && string.Equals(uri.Scheme, Request.Scheme, StringComparison.OrdinalIgnoreCase)
                && string.Equals(uri.Host, Request.Host.Host, StringComparison.OrdinalIgnoreCase)
                && uri.Port == (Request.Host.Port ?? (Request.IsHttps ? 443 : 80))
                && Url.IsLocalUrl(uri.PathAndQuery))
            {
                return LocalRedirect(uri.PathAndQuery);
            }

            return RedirectToAction(fallbackAction, fallbackController, new { area = "Admin" });
        }

        private static string StatusLabel(string status) => status switch
        {
            "Confirmed" => "Təsdiqlənib",
            "Cancelled" => "Ləğv edilib",
            "Pending" => "Gözləyir",
            "Rejected" => "Rədd edilib",
            "AwaitingPayment" => "Ödəniş gözlənilir",
            "PaymentExpired" => "Ödəniş vaxtı bitib",
            _ => status
        };

        private static string TypeLabel(string type) => type switch
        {
            "Hourly" => "Saatlıq",
            "Monthly" => "Aylıq",
            _ => type
        };

        private static string GroupByLabel(RevenueGroupBy g) => g switch
        {
            RevenueGroupBy.Week => "Həftəlik",
            RevenueGroupBy.Month => "Aylıq",
            _ => "Günlük"
        };

        private static string PeriodLabel(DateTime start, RevenueGroupBy g) => g switch
        {
            RevenueGroupBy.Month => $"{AzMonths[start.Month - 1]} {start.Year}",
            RevenueGroupBy.Week => $"{start:dd.MM.yyyy} həftəsi",
            _ => start.ToString("dd.MM.yyyy")
        };

        private static async Task<string?> TryReadErrorAsync(HttpResponseMessage response)
        {
            try
            {
                var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);
                return error?.Error;
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
                return null;
            }
        }
    }
}