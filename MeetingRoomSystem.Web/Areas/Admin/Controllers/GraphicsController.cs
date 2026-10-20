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
            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<DashboardSummaryDto>(JsonOptions)
                : null;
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
