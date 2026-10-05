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

        [HttpGet]
        public async Task<IActionResult> Index(DateTime? dateFrom, DateTime? dateTo, RevenueGroupBy groupBy = RevenueGroupBy.Day)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var url = $"api/analytics/dashboard?groupBy={groupBy}";
            if (dateFrom.HasValue) url += $"&from={Uri.EscapeDataString(dateFrom.Value.ToString("o"))}";
            if (dateTo.HasValue) url += $"&to={Uri.EscapeDataString(dateTo.Value.ToEndOfDayParam())}";

            var response = await client.GetAsync(url);
            var dashboard = response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<DashboardSummaryDto>(JsonOptions)
                : null;

            if (dashboard == null)
                TempData["Error"] = "Gəlir məlumatı yüklənərkən xəta baş verdi.";

            ViewData["DateFrom"] = dateFrom;
            ViewData["DateTo"] = dateTo;
            ViewData["GroupBy"] = groupBy;
            ViewData["Stats"] = dashboard?.Summary;
            ViewData["RevenueTrend"] = dashboard?.RevenueTrend;

            return View();
        }
    }
}