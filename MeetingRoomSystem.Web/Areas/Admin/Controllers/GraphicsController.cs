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
    public class GraphicsController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        public GraphicsController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewData["Dashboard"] = await LoadDashboardAsync(null, null, RevenueGroupBy.Day, 6);
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Detail(string? chart, DateTime? dateFrom, DateTime? dateTo, RevenueGroupBy groupBy = RevenueGroupBy.Day)
        {
            if (!GraphicsCharts.All.Contains(chart ?? string.Empty))
                return RedirectToAction(nameof(Index));

            ViewData["Chart"] = chart;
            ViewData["DateFrom"] = dateFrom;
            ViewData["DateTo"] = dateTo;
            ViewData["GroupBy"] = groupBy;
            ViewData["Dashboard"] = await LoadDashboardAsync(dateFrom, dateTo, groupBy, 20);

            return View();
        }

        private async Task<DashboardSummaryDto?> LoadDashboardAsync(DateTime? dateFrom, DateTime? dateTo, RevenueGroupBy groupBy, int topCount)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var url = $"api/analytics/dashboard?groupBy={groupBy}&topRoomsCount={topCount}&topOrganisersCount={topCount}";
            if (dateFrom.HasValue) url += $"&from={Uri.EscapeDataString(dateFrom.Value.ToString("o"))}";
            if (dateTo.HasValue) url += $"&to={Uri.EscapeDataString(dateTo.Value.ToEndOfDayParam())}";

            var response = await client.GetAsync(url);
            var dashboard = response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<DashboardSummaryDto>(JsonOptions)
                : null;

            if (dashboard == null) return null;

            var eventPoints = await LoadEventRevenueAsync(client, dateFrom, dateTo, groupBy);
            if (eventPoints.Count == 0) return dashboard;

            return dashboard with { RevenueTrend = MergeEventRevenue(dashboard.RevenueTrend, eventPoints) };
        }

        private async Task<Dictionary<DateTime, decimal>> LoadEventRevenueAsync(
            HttpClient client, DateTime? dateFrom, DateTime? dateTo, RevenueGroupBy groupBy)
        {
            var result = new Dictionary<DateTime, decimal>();
            try
            {
                var url = "api/events/admin/revenue";
                var parts = new List<string>();
                if (dateFrom.HasValue) parts.Add($"from={Uri.EscapeDataString(dateFrom.Value.ToString("yyyy-MM-ddTHH:mm:ss"))}");
                if (dateTo.HasValue) parts.Add($"to={Uri.EscapeDataString(dateTo.Value.ToEndOfDayParam())}");
                if (parts.Count > 0) url += "?" + string.Join("&", parts);

                var response = await client.GetAsync(url);
                if (!response.IsSuccessStatusCode) return result;

                var revenue = await response.Content.ReadFromJsonAsync<EventRevenueDto>(JsonOptions);
                if (revenue == null) return result;

                foreach (var row in revenue.Items.Where(r => r.OurShare > 0))
                {
                    var key = PeriodStart(row.StartTime, groupBy);
                    result[key] = result.GetValueOrDefault(key) + row.OurShare;
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
            }

            return result;
        }

        private static RevenueTrendDto MergeEventRevenue(RevenueTrendDto? trend, Dictionary<DateTime, decimal> eventPoints)
        {
            var points = (trend?.Points ?? new List<RevenuePointDto>()).ToDictionary(p => p.PeriodStart.Date);

            foreach (var (period, amount) in eventPoints)
            {
                points[period] = points.TryGetValue(period, out var existing)
                    ? existing with { Revenue = existing.Revenue + amount }
                    : new RevenuePointDto(period, 0, amount);
            }

            var merged = points.Values.OrderBy(p => p.PeriodStart).ToList();
            return new RevenueTrendDto(merged, (trend?.TotalRevenue ?? 0) + eventPoints.Values.Sum());
        }

        private static DateTime PeriodStart(DateTime value, RevenueGroupBy groupBy)
        {
            var date = value.Date;
            return groupBy switch
            {
                RevenueGroupBy.Week => date.AddDays(-(((int)date.DayOfWeek + 6) % 7)),
                RevenueGroupBy.Month => new DateTime(date.Year, date.Month, 1),
                _ => date,
            };
        }
    }

    public static class GraphicsCharts
    {
        public static readonly string[] All =
        {
            "status", "top-rooms", "room-revenue", "revenue-trend",
            "cancellation-trend", "top-organisers", "room-cancellations"
        };
    }
}
