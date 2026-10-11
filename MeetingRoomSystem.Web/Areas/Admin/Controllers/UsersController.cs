using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities.Enums;
using MeetingRoomSystem.Web.ViewModels.Admin.Users;

namespace MeetingRoomSystem.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private const int PageSize = 10;
        private const int UpcomingListLimit = 50;

        public UsersController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search, string? status, int page = 1)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var url = $"api/accounts?page={page}&pageSize={PageSize}";
            if (!string.IsNullOrWhiteSpace(search)) url += $"&search={Uri.EscapeDataString(search)}";
            if (status == "blocked") url += "&blocked=true";
            else if (status == "active") url += "&blocked=false";

            var result = new PagedResultDto<UserDto>(new List<UserDto>(), page, PageSize, 0);

            var response = await client.GetAsync(url);
            if (response.IsSuccessStatusCode)
            {
                result = await response.Content.ReadFromJsonAsync<PagedResultDto<UserDto>>(JsonOptions) ?? result;
            }
            else
            {
                TempData["Error"] = "İstifadəçilər yüklənərkən xəta baş verdi.";
            }

            ViewData["Stats"] = await GetStatsAsync(client, result.Items.Select(u => u.Id));
            ViewData["Search"] = search;
            ViewData["Status"] = status;
            return View(result);
        }

        [HttpGet]
        public async Task<IActionResult> Details(string id, BookingStatus? status, int page = 1)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var userResponse = await client.GetAsync($"api/accounts/{Uri.EscapeDataString(id)}");
            if (userResponse.StatusCode == HttpStatusCode.NotFound)
                return NotFound();

            if (!userResponse.IsSuccessStatusCode)
            {
                TempData["Error"] = "İstifadəçi məlumatları yüklənərkən xəta baş verdi.";
                return RedirectToAction(nameof(Index));
            }

            var user = await userResponse.Content.ReadFromJsonAsync<UserDto>(JsonOptions);
            if (user == null)
                return NotFound();

            var statsMap = await GetStatsAsync(client, new[] { id });
            var stats = statsMap.TryGetValue(id, out var s) ? s : new CustomerStatsDto(id, 0, 0, 0, 0, 0m);

            var bakuZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku");
            var nowBaku = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, bakuZone);

            var historyUrl = $"api/bookings?organiserId={Uri.EscapeDataString(id)}&page={page}&pageSize={PageSize}";
            if (status.HasValue) historyUrl += $"&status={status.Value}";

            var history = new PagedResultDto<BookingDto>(new List<BookingDto>(), page, PageSize, 0);
            var historyResponse = await client.GetAsync(historyUrl);
            if (historyResponse.IsSuccessStatusCode)
            {
                history = await historyResponse.Content.ReadFromJsonAsync<PagedResultDto<BookingDto>>(JsonOptions) ?? history;
            }
            else
            {
                TempData["Error"] = "Bronlar yüklənərkən xəta baş verdi.";
            }

            var upcomingUrl = $"api/bookings?organiserId={Uri.EscapeDataString(id)}&status=Confirmed" +
                              $"&dateFrom={Uri.EscapeDataString(nowBaku.ToString("o"))}&sortAscending=true&pageSize={UpcomingListLimit}";

            var upcoming = new List<BookingDto>();
            var upcomingResponse = await client.GetAsync(upcomingUrl);
            if (upcomingResponse.IsSuccessStatusCode)
            {
                var upcomingPage = await upcomingResponse.Content.ReadFromJsonAsync<PagedResultDto<BookingDto>>(JsonOptions);
                upcoming = upcomingPage?.Items.Where(b => b.StartTime > nowBaku).ToList() ?? new List<BookingDto>();
            }

            var vm = new UserDetailsVM
            {
                User = user,
                Stats = stats,
                Upcoming = upcoming,
                History = history,
                StatusFilter = status,
                NowBaku = nowBaku
            };

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> CancelUpcoming(string id, string? reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "Ləğv səbəbi tələb olunur.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.PostAsJsonAsync(
                $"api/bookings/organisers/{Uri.EscapeDataString(id)}/cancel-upcoming",
                new { Reason = reason.Trim() });

            if (!response.IsSuccessStatusCode)
            {
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Bronlar ləğv edilərkən xəta baş verdi.";
            }
            else
            {
                var result = await response.Content.ReadFromJsonAsync<CancelUpcomingResultDto>(JsonOptions);
                TempData["Success"] = result is { CancelledCount: > 0 }
                    ? $"{result.CancelledCount} gələcək bron ləğv edildi."
                    : "Ləğv ediləcək gələcək bron tapılmadı.";
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        public Task<IActionResult> Block(string id, string? returnUrl = null)
            => SetBlockedAsync(id, true, returnUrl);

        [HttpPost]
        public Task<IActionResult> Unblock(string id, string? returnUrl = null)
            => SetBlockedAsync(id, false, returnUrl);

        private async Task<IActionResult> SetBlockedAsync(string id, bool block, string? returnUrl)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var action = block ? "block" : "unblock";
            var response = await client.PutAsync($"api/accounts/{Uri.EscapeDataString(id)}/{action}", null);

            if (!response.IsSuccessStatusCode)
            {
                TempData["Error"] = await TryReadErrorAsync(response)
                    ?? (block ? "İstifadəçi bloklanarkən xəta baş verdi." : "İstifadəçi aktivləşdirilərkən xəta baş verdi.");
            }
            else
            {
                TempData["Success"] = block
                    ? "İstifadəçi bloklandı. Artıq sistemə daxil ola və yeni bron edə bilməz. Mövcud bronları saxlanılıb."
                    : "İstifadəçi aktivləşdirildi.";
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction(nameof(Index));
        }

        private async Task<Dictionary<string, CustomerStatsDto>> GetStatsAsync(HttpClient client, IEnumerable<string> ids)
        {
            var idList = ids.Distinct().ToList();
            if (idList.Count == 0)
                return new Dictionary<string, CustomerStatsDto>();

            var query = string.Join("&", idList.Select(i => $"organiserIds={Uri.EscapeDataString(i)}"));
            var response = await client.GetAsync($"api/bookings/customer-stats?{query}");
            if (!response.IsSuccessStatusCode)
                return new Dictionary<string, CustomerStatsDto>();

            var items = await response.Content.ReadFromJsonAsync<List<CustomerStatsDto>>(JsonOptions)
                        ?? new List<CustomerStatsDto>();

            return items.ToDictionary(s => s.OrganiserId);
        }

        private async Task<string?> TryReadErrorAsync(HttpResponseMessage response)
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