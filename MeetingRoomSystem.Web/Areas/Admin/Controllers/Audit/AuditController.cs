using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using MeetingRoomSystem.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomSystem.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class AuditController : Controller
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
        private static readonly TimeZoneInfo Baku = TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku");

        private readonly IHttpClientFactory _httpClientFactory;

        public AuditController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? entityType, long? entityId, string? entityKey, string? kind, string? search, string? from, string? to, int page = 1)
        {
            var vm = new AuditViewModel
            {
                EntityType = entityType is "Room" or "Event" or "Floor" or "Equipment" or "User" or "Review" ? entityType : string.Empty,
                EntityId = entityId,
                EntityKey = entityKey,
                Action = kind ?? string.Empty,
                Search = search,
                From = from,
                To = to,
            };

            var parts = new List<string> { $"page={Math.Max(1, page)}", "pageSize=30" };
            if (!string.IsNullOrEmpty(vm.EntityType)) parts.Add($"entityType={vm.EntityType}");
            if (entityId.HasValue) parts.Add($"entityId={entityId.Value}");
            if (!string.IsNullOrWhiteSpace(entityKey)) parts.Add($"entityKey={Uri.EscapeDataString(entityKey)}");
            if (!string.IsNullOrWhiteSpace(kind)) parts.Add($"action={Uri.EscapeDataString(kind)}");
            if (!string.IsNullOrWhiteSpace(search)) parts.Add($"search={Uri.EscapeDataString(search.Trim())}");

            if (TryParseDay(from, out var fromDay))
                parts.Add("from=" + Uri.EscapeDataString(ToUtc(fromDay).ToString("o", CultureInfo.InvariantCulture)));
            if (TryParseDay(to, out var toDay))
                parts.Add("to=" + Uri.EscapeDataString(ToUtc(toDay.AddDays(1)).ToString("o", CultureInfo.InvariantCulture)));

            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                var response = await client.GetAsync("api/audit?" + string.Join("&", parts));
                if (response.IsSuccessStatusCode)
                    vm.Page = await response.Content.ReadFromJsonAsync<AuditPageDto>(JsonOptions) ?? new AuditPageDto();
                else
                    vm.ApiError = true;
            }
            catch (HttpRequestException)
            {
                vm.ApiError = true;
            }

            return View(vm);
        }

        private static bool TryParseDay(string? value, out DateTime day) =>
            DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);

        private static DateTime ToUtc(DateTime bakuLocal) =>
            TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(bakuLocal, DateTimeKind.Unspecified), Baku);
    }
}
