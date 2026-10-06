using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.ViewModels.Admin.Floors;

namespace MeetingRoomSystem.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class FloorsController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private const int PageSize = 10;
        private const int ArchivedPageSize = 10;

        public FloorsController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search, int page = 1, string? archivedSearch = null, int archivedPage = 1)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var activeUrl = $"api/floors?page={page}&pageSize={PageSize}";
            if (!string.IsNullOrWhiteSpace(search))
                activeUrl += $"&search={Uri.EscapeDataString(search)}";

            var activeResult = new PagedResultDto<FloorDto>(new List<FloorDto>(), page, PageSize, 0);

            var activeResponse = await client.GetAsync(activeUrl);
            if (activeResponse.IsSuccessStatusCode)
            {
                activeResult = await activeResponse.Content.ReadFromJsonAsync<PagedResultDto<FloorDto>>(JsonOptions)
                               ?? activeResult;
            }
            else
            {
                TempData["Error"] = "Mərtəbələr yüklənərkən xəta baş verdi.";
            }

            var archivedUrl = "api/floors/archived";
            if (!string.IsNullOrWhiteSpace(archivedSearch))
                archivedUrl += $"?search={Uri.EscapeDataString(archivedSearch)}";

            var archivedResponse = await client.GetAsync(archivedUrl);
            var allArchived = archivedResponse.IsSuccessStatusCode
                ? await archivedResponse.Content.ReadFromJsonAsync<List<FloorDto>>(JsonOptions) ?? new()
                : new List<FloorDto>();

            var archivedTotalCount = allArchived.Count;
            var archivedItems = allArchived
                .Skip((archivedPage - 1) * ArchivedPageSize)
                .Take(ArchivedPageSize)
                .ToList();
            var archivedTotalPages = archivedTotalCount == 0
                ? 0
                : (int)Math.Ceiling(archivedTotalCount / (double)ArchivedPageSize);

            ViewData["Search"] = search;
            ViewData["ArchivedSearch"] = archivedSearch;
            ViewData["ArchivedItems"] = archivedItems;
            ViewData["ArchivedPage"] = archivedPage;
            ViewData["ArchivedTotalPages"] = archivedTotalPages;
            ViewData["ArchivedTotalCount"] = archivedTotalCount;

            return View(activeResult);
        }

        [HttpGet]
        public async Task<IActionResult> ActiveFloors(string? search, int page = 1)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var activeUrl = $"api/floors?page={page}&pageSize={PageSize}";
            if (!string.IsNullOrWhiteSpace(search))
                activeUrl += $"&search={Uri.EscapeDataString(search)}";

            var activeResult = new PagedResultDto<FloorDto>(new List<FloorDto>(), page, PageSize, 0);

            var activeResponse = await client.GetAsync(activeUrl);
            if (activeResponse.IsSuccessStatusCode)
            {
                activeResult = await activeResponse.Content.ReadFromJsonAsync<PagedResultDto<FloorDto>>(JsonOptions)
                               ?? activeResult;
            }
            else
            {
                TempData["Error"] = "Mərtəbələr yüklənərkən xəta baş verdi.";
            }

            ViewData["Search"] = search;

            return View(activeResult);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new FloorFormVM());
        }

        [HttpPost]
        public async Task<IActionResult> Create(FloorFormVM model)
        {
            if (!ModelState.IsValid) return View(model);

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.PostAsJsonAsync("api/floors", new { Name = model.Name });

            if (!response.IsSuccessStatusCode)
            {
                await AddApiErrorAsync(response);
                return View(model);
            }

            TempData["Success"] = "Mərtəbə uğurla əlavə olundu.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(long id)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.GetAsync($"api/floors/{id}");

            if (!response.IsSuccessStatusCode)
            {
                TempData["Error"] = "Mərtəbə tapılmadı.";
                return RedirectToAction(nameof(Index));
            }

            var floor = await response.Content.ReadFromJsonAsync<FloorDto>(JsonOptions);
            if (floor is null)
            {
                TempData["Error"] = "Mərtəbə tapılmadı.";
                return RedirectToAction(nameof(Index));
            }

            return View(new FloorFormVM { Id = floor.Id, Name = floor.Name });
        }

        [HttpPost]
        public async Task<IActionResult> Edit(long id, FloorFormVM model)
        {
            if (!ModelState.IsValid) return View(model);

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.PutAsJsonAsync($"api/floors/{id}", new { Name = model.Name });

            if (!response.IsSuccessStatusCode)
            {
                await AddApiErrorAsync(response);
                return View(model);
            }

            TempData["Success"] = "Mərtəbə uğurla yeniləndi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(long id)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.DeleteAsync($"api/floors/{id}");

            if (!response.IsSuccessStatusCode)
            {
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Mərtəbə silinərkən xəta baş verdi.";
            }
            else
            {
                TempData["Success"] = "Mərtəbə silindi.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Restore(long id)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.PutAsync($"api/floors/{id}/restore", null);

            if (!response.IsSuccessStatusCode)
            {
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Mərtəbə aktivləşdirilərkən xəta baş verdi.";
            }
            else
            {
                TempData["Success"] = "Mərtəbə aktivləşdirildi.";
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task AddApiErrorAsync(HttpResponseMessage response)
        {
            var error = await TryReadErrorAsync(response);
            ModelState.AddModelError(string.Empty, error ?? "Xəta baş verdi, zəhmət olmasa yenidən cəhd edin.");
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