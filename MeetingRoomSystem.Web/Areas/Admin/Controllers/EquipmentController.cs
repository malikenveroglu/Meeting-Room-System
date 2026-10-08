using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities.Enums;
using MeetingRoomSystem.Web.Utilities.Extensions;
using MeetingRoomSystem.Web.ViewModels.Admin.Equipment;

namespace MeetingRoomSystem.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class EquipmentController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private const int MaxPhotoSizeMb = 5;
        private const int PageSize = 10;
        private const int ArchivedPageSize = 10;

        public EquipmentController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search, int page = 1, string? archivedSearch = null, int archivedPage = 1)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var activeUrl = $"api/equipment?page={page}&pageSize={PageSize}";
            if (!string.IsNullOrWhiteSpace(search))
                activeUrl += $"&search={Uri.EscapeDataString(search)}";

            var activeResult = new PagedResultDto<EquipmentDto>(new List<EquipmentDto>(), page, PageSize, 0);

            var activeResponse = await client.GetAsync(activeUrl);
            if (activeResponse.IsSuccessStatusCode)
            {
                activeResult = await activeResponse.Content.ReadFromJsonAsync<PagedResultDto<EquipmentDto>>(JsonOptions)
                               ?? activeResult;
            }
            else
            {
                TempData["Error"] = "Avadanlıqlar yüklənərkən xəta baş verdi.";
            }

            var archivedUrl = "api/equipment/archived";
            if (!string.IsNullOrWhiteSpace(archivedSearch))
                archivedUrl += $"?search={Uri.EscapeDataString(archivedSearch)}";

            var archivedResponse = await client.GetAsync(archivedUrl);
            var allArchived = archivedResponse.IsSuccessStatusCode
                ? await archivedResponse.Content.ReadFromJsonAsync<List<EquipmentDto>>(JsonOptions) ?? new()
                : new List<EquipmentDto>();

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
        public async Task<IActionResult> ActiveEquipment(string? search, int page = 1)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var activeUrl = $"api/equipment?page={page}&pageSize={PageSize}";
            if (!string.IsNullOrWhiteSpace(search))
                activeUrl += $"&search={Uri.EscapeDataString(search)}";

            var activeResult = new PagedResultDto<EquipmentDto>(new List<EquipmentDto>(), page, PageSize, 0);

            var activeResponse = await client.GetAsync(activeUrl);
            if (activeResponse.IsSuccessStatusCode)
            {
                activeResult = await activeResponse.Content.ReadFromJsonAsync<PagedResultDto<EquipmentDto>>(JsonOptions)
                               ?? activeResult;
            }
            else
            {
                TempData["Error"] = "Avadanlıqlar yüklənərkən xəta baş verdi.";
            }

            ViewData["Search"] = search;

            return View(activeResult);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new EquipmentFormVM());
        }

        [HttpPost]
        public async Task<IActionResult> Create(EquipmentFormVM model)
        {
            if (!ModelState.IsValid) return View(model);

            if (model.Photo != null && !ValidatePhoto(model.Photo, nameof(model.Photo)))
                return View(model);

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.PostAsJsonAsync("api/equipment", new
            {
                Name = model.Name,
                DefaultRoomTypes = model.DefaultForRoomTypes.ToFlags(),
                DefaultTiers = model.DefaultForTiers.TierFlags()
            });

            if (!response.IsSuccessStatusCode)
            {
                await AddApiErrorAsync(response);
                return View(model);
            }

            var created = await response.Content.ReadFromJsonAsync<EquipmentDto>(JsonOptions);

            if (model.Photo != null && created != null)
            {
                var photoResponse = await client.PostPhotoAsync($"api/equipment/{created.Id}/photo", model.Photo);
                if (!photoResponse.IsSuccessStatusCode)
                    TempData["Error"] = "Avadanlıq yaradıldı, lakin şəkil yüklənmədi — redaktə edərək yenidən cəhd edin.";
            }

            TempData["Success"] ??= "Avadanlıq uğurla əlavə olundu.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(long id)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.GetAsync($"api/equipment/{id}");

            if (!response.IsSuccessStatusCode)
            {
                TempData["Error"] = "Avadanlıq tapılmadı.";
                return RedirectToAction(nameof(Index));
            }

            var equipment = await response.Content.ReadFromJsonAsync<EquipmentDto>(JsonOptions);
            if (equipment is null)
            {
                TempData["Error"] = "Avadanlıq tapılmadı.";
                return RedirectToAction(nameof(Index));
            }

            return View(new EquipmentFormVM
            {   
                Id = equipment.Id,
                Name = equipment.Name,
                ExistingPhotoUrl = equipment.PhotoUrl,
                DefaultForRoomTypes = RoomTypeExtensions.RoomTypesFromFlags(equipment.DefaultRoomTypes),
                DefaultForTiers = RoomTypeExtensions.TiersFromFlags(equipment.DefaultTiers)
            });
        }

        [HttpPost]
        public async Task<IActionResult> Edit(long id, EquipmentFormVM model)
        {
            if (!ModelState.IsValid) return View(model);

            if (model.Photo != null && !ValidatePhoto(model.Photo, nameof(model.Photo)))
                return View(model);

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.PutAsJsonAsync($"api/equipment/{id}", new
            {
                Name = model.Name,
                DefaultRoomTypes = model.DefaultForRoomTypes.ToFlags(),
                DefaultTiers = model.DefaultForTiers.TierFlags()
            });

            if (!response.IsSuccessStatusCode)
            {
                await AddApiErrorAsync(response);
                return View(model);
            }

            if (model.Photo != null)
            {
                var photoResponse = await client.PostPhotoAsync($"api/equipment/{id}/photo", model.Photo);
                if (!photoResponse.IsSuccessStatusCode)
                    TempData["Error"] = "Məlumatlar yeniləndi, lakin şəkil yüklənmədi.";
            }

            TempData["Success"] ??= "Avadanlıq uğurla yeniləndi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(long id)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.DeleteAsync($"api/equipment/{id}");

            if (!response.IsSuccessStatusCode)
            {
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Avadanlıq silinərkən xəta baş verdi.";
            }
            else
            {
                TempData["Success"] = "Avadanlıq silindi.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Restore(long id)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.PutAsync($"api/equipment/{id}/restore", null);

            if (!response.IsSuccessStatusCode)
            {
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Avadanlıq aktivləşdirilərkən xəta baş verdi.";
            }
            else
            {
                TempData["Success"] = "Avadanlıq aktivləşdirildi.";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool ValidatePhoto(IFormFile photo, string fieldName)
        {
            if (!photo.ValidateSize(FileSize.MB, MaxPhotoSizeMb))
            {
                ModelState.AddModelError(fieldName, $"Şəkil {MaxPhotoSizeMb}MB-dan böyük ola bilməz.");
                return false;
            }

            if (!photo.ValidateType("image"))
            {
                ModelState.AddModelError(fieldName, "Yalnız şəkil faylı (jpg, png, webp) yükləyə bilərsiniz.");
                return false;
            }

            return true;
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