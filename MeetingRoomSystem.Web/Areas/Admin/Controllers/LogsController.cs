using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using MeetingRoomSystem.Web.Logging;
using MeetingRoomSystem.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomSystem.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class LogsController : Controller
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IWebHostEnvironment _environment;

        public LogsController(IHttpClientFactory httpClientFactory, IWebHostEnvironment environment)
        {
            _httpClientFactory = httpClientFactory;
            _environment = environment;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? date, string? source, string? level, string? user, string? search,
            string? requestId, bool onlyRequests = false, bool onlyBusiness = false, int take = 300)
        {
            var day = DateOnly.FromDateTime(DateTime.Now);
            if (!string.IsNullOrWhiteSpace(date))
                DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);

            source = source is "web" or "api" ? source : "all";
            level = level is "WRN" or "ERR" ? level : string.Empty;
            take = Math.Clamp(take, 50, 1000);

            var vm = new LogsViewModel
            {
                Date = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Source = source,
                Level = level,
                User = user,
                Search = search,
                RequestId = requestId,
                OnlyRequests = onlyRequests,
                OnlyBusiness = onlyBusiness,
                Take = take,
            };

            var query = new LogQuery(day, level, user, search, requestId, onlyRequests, take, onlyBusiness);
            var entries = new List<LogEntryDto>();

            if (source is "all" or "web")
            {
                var web = LogFileReader.Read(Path.Combine(_environment.ContentRootPath, "logs"), "web", query);
                entries.AddRange(web.Entries);
                vm.TotalMatched += web.TotalMatched;
                vm.WebFileFound = web.FileFound;
            }

            if (source is "all" or "api")
            {
                var api = await LoadApiAsync(vm, query);
                if (api != null)
                {
                    entries.AddRange(api.Entries);
                    vm.TotalMatched += api.TotalMatched;
                    vm.ApiFileFound = api.FileFound;
                }
            }

            vm.Entries = entries.OrderByDescending(e => e.Time).Take(take).ToList();
            return View(vm);
        }

        private async Task<LogPageDto?> LoadApiAsync(LogsViewModel vm, LogQuery query)
        {
            try
            {
                var parts = new List<string>
                {
                    $"date={vm.Date}",
                    $"take={query.Take}",
                    $"onlyRequests={query.OnlyRequests.ToString().ToLowerInvariant()}",
                    $"onlyBusiness={query.OnlyBusiness.ToString().ToLowerInvariant()}",
                };
                if (!string.IsNullOrWhiteSpace(query.MinLevel)) parts.Add($"level={Uri.EscapeDataString(query.MinLevel)}");
                if (!string.IsNullOrWhiteSpace(query.User)) parts.Add($"user={Uri.EscapeDataString(query.User)}");
                if (!string.IsNullOrWhiteSpace(query.Search)) parts.Add($"search={Uri.EscapeDataString(query.Search)}");
                if (!string.IsNullOrWhiteSpace(query.RequestId)) parts.Add($"requestId={Uri.EscapeDataString(query.RequestId.Trim())}");

                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                var response = await client.GetAsync("api/logs?" + string.Join("&", parts));
                if (!response.IsSuccessStatusCode)
                {
                    vm.ApiError = true;
                    return null;
                }

                return await response.Content.ReadFromJsonAsync<LogPageDto>(JsonOptions);
            }
            catch (HttpRequestException)
            {
                vm.ApiError = true;
                return null;
            }
        }
    }
}
