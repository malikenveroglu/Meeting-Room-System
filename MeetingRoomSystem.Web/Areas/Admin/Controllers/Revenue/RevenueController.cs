using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities.Enums;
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
    public class RevenueController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        public RevenueController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        private static readonly Dictionary<string, (string Kind, string Title, string AmountLabel, string Note)> Details = new()
        {
            ["revenue"] = ("Revenue", "Ümumi gəlirə daxil olan bronlar", "Gəlir",
                "Gəlir = təsdiqlənmiş bronlar + gec ləğv edilmiş (pul geri verilməyən) bronlar. Orta bron qiyməti = ümumi gəlir ÷ bu siyahıdakı bron sayı."),
            ["confirmed"] = ("Confirmed", "Təsdiqlənmiş bronlar", "Məbləğ",
                "Statusu «Təsdiqlənib» olan bronlar."),
            ["refunded"] = ("Refunded", "Geri qaytarılan bronlar", "Qaytarılan",
                "Ləğvdən və ya vaxt/otaq dəyişikliyindən müştəriyə faktiki qaytarılmış məbləğ. Bu məbləğlər gəlirə aid deyil."),
            ["refund-pending"] = ("RefundPending", "Geri ödənişi gözləyən bronlar", "Qaytarılmalı",
                "Geri ödənişi icra olunmayan (ödəniş sistemi uğursuz olan) bronlar. Müştəriyə qaytarılmalıdır."),
            ["forfeited"] = ("Forfeited", "Gec ləğv edilən bronlar", "Gəlir",
                "Gec ləğv edilmiş bronlar: pul geri verilmir və gəlirə daxildir."),
            ["awaiting"] = ("Awaiting", "Ödənişi gözlənilən bronlar", "Məbləğ",
                "Admin təsdiqləyib, ödənişi gözlənilən (15 dəqiqəlik müddəti bitməyən) bronlar. Vaxtı bitənlər siyahıya daxil deyil."),
            ["change-refund"] = ("ChangeRefund", "Gözlənilən geri ödəniş (təsdiq gözləyən sorğular)", "Qaytarılacaq",
                "Admin təsdiqini gözləyən və qiyməti azaldan sorğular. Təsdiq olunarsa fərq müştəriyə qaytarılacaq."),
        };

        [HttpGet]
        public async Task<IActionResult> Index(DateTime? dateFrom, DateTime? dateTo, RevenueGroupBy groupBy = RevenueGroupBy.Day, string? detail = null)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var url = $"api/analytics/dashboard?groupBy={groupBy}";
            if (dateFrom.HasValue) url += $"&from={Uri.EscapeDataString(dateFrom.Value.ToString("o"))}";
            if (dateTo.HasValue) url += $"&to={Uri.EscapeDataString(dateTo.Value.ToEndOfDayParam())}";

            var response = await client.GetAsync(url);
            var dashboard = response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<DashboardSummaryDto>(JsonOptions)
                : null;

            var eventRevenueUrl = "api/events/admin/revenue";
            var eventParams = new List<string>();
            if (dateFrom.HasValue) eventParams.Add($"from={Uri.EscapeDataString(dateFrom.Value.ToString("yyyy-MM-ddTHH:mm:ss"))}");
            if (dateTo.HasValue) eventParams.Add($"to={Uri.EscapeDataString(dateTo.Value.ToEndOfDayParam())}");
            if (eventParams.Count > 0) eventRevenueUrl += "?" + string.Join("&", eventParams);

            try
            {
                var eventResponse = await client.GetAsync(eventRevenueUrl);
                ViewData["EventRevenue"] = eventResponse.IsSuccessStatusCode
                    ? await eventResponse.Content.ReadFromJsonAsync<EventRevenueDto>(JsonOptions)
                    : null;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                ViewData["EventRevenue"] = null;
            }

            if (detail == "events")
                ViewData["Detail"] = "events";

            if (detail != null && Details.TryGetValue(detail, out var d))
            {
                var detailUrl = $"api/analytics/revenue-details?kind={d.Kind}";
                if (dateFrom.HasValue) detailUrl += $"&from={Uri.EscapeDataString(dateFrom.Value.ToString("o"))}";
                if (dateTo.HasValue) detailUrl += $"&to={Uri.EscapeDataString(dateTo.Value.ToEndOfDayParam())}";

                var detailResponse = await client.GetAsync(detailUrl);
                ViewData["Detail"] = detail;
                ViewData["DetailTitle"] = d.Title;
                ViewData["DetailAmountLabel"] = d.AmountLabel;
                ViewData["DetailNote"] = d.Note;
                ViewData["DetailData"] = detailResponse.IsSuccessStatusCode
                    ? await detailResponse.Content.ReadFromJsonAsync<RevenueDetailsDto>(JsonOptions)
                    : null;
            }

            ViewData["DateFrom"] = dateFrom;
            ViewData["DateTo"] = dateTo;
            ViewData["GroupBy"] = groupBy;
            ViewData["Stats"] = dashboard?.Summary;
            ViewData["RevenueTrend"] = dashboard?.RevenueTrend;

            return View();
        }
    }
}