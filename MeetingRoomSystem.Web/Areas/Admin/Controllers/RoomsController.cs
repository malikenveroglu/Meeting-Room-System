using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities.Enums;
using MeetingRoomSystem.Web.Utilities.Extensions;
using MeetingRoomSystem.Web.ViewModels.Admin.Rooms;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MeetingRoomSystem.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class RoomsController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private const int MaxPhotosPerRoom = 4;
        private const int MaxPhotoSizeMb = 5;

        public RoomsController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            long? floorId,
            int? minCapacity,
            int? maxCapacity,
            RoomTier? tier,
            decimal? minPrice,
            decimal? maxPrice,
            long[]? equipmentIds,
            int page = 1,
            string? archivedSearch = null,
            long? archivedFloorId = null,
            int? archivedMinCapacity = null,
            int? archivedMaxCapacity = null,
            RoomTier? archivedTier = null,
            decimal? archivedMinPrice = null,
            decimal? archivedMaxPrice = null,
            long[]? archivedEquipmentIds = null,
            int archivedPage = 1)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var url = $"api/rooms?page={page}&pageSize=10";
            if (!string.IsNullOrWhiteSpace(search))
                url += $"&search={Uri.EscapeDataString(search)}";
            if (floorId is > 0)
                url += $"&floorId={floorId}";
            if (minCapacity is > 0)
                url += $"&minCapacity={minCapacity}";
            if (maxCapacity is > 0)
                url += $"&maxCapacity={maxCapacity}";
            if (tier.HasValue)
                url += $"&tier={(int)tier.Value}";
            if (minPrice is > 0)
                url += $"&minPricePerHour={minPrice}";
            if (maxPrice is > 0)
                url += $"&maxPricePerHour={maxPrice}";
            if (equipmentIds != null)
                foreach (var eqId in equipmentIds)
                    url += $"&equipmentIds={eqId}";

            var response = await client.GetAsync(url);
            PagedResultDto<RoomDto> result;

            if (!response.IsSuccessStatusCode)
            {
                TempData["Error"] = "Otaqlar yüklənərkən xəta baş verdi.";
                result = new PagedResultDto<RoomDto>(new List<RoomDto>(), 1, 10, 0);
            }
            else
            {
                result = await response.Content.ReadFromJsonAsync<PagedResultDto<RoomDto>>(JsonOptions)
                          ?? new PagedResultDto<RoomDto>(new List<RoomDto>(), 1, 10, 0);
            }

            var floorsResponse = await client.GetAsync("api/floors?pageSize=1000");
            var floors = floorsResponse.IsSuccessStatusCode
                ? (await floorsResponse.Content.ReadFromJsonAsync<PagedResultDto<FloorDto>>(JsonOptions))?.Items ?? new()
                : new List<FloorDto>();

            var equipmentResponse = await client.GetAsync("api/equipment?pageSize=1000");
            var availableEquipment = equipmentResponse.IsSuccessStatusCode
                ? (await equipmentResponse.Content.ReadFromJsonAsync<PagedResultDto<EquipmentDto>>(JsonOptions))?.Items ?? new()
                : new List<EquipmentDto>();

            var archivedParams = new List<string>();
            if (!string.IsNullOrWhiteSpace(archivedSearch))
                archivedParams.Add($"search={Uri.EscapeDataString(archivedSearch)}");
            if (archivedFloorId is > 0)
                archivedParams.Add($"floorId={archivedFloorId}");
            if (archivedMinCapacity is > 0)
                archivedParams.Add($"minCapacity={archivedMinCapacity}");
            if (archivedMaxCapacity is > 0)
                archivedParams.Add($"maxCapacity={archivedMaxCapacity}");
            if (archivedTier.HasValue)
                archivedParams.Add($"tier={(int)archivedTier.Value}");
            if (archivedMinPrice is > 0)
                archivedParams.Add($"minPricePerHour={archivedMinPrice}");
            if (archivedMaxPrice is > 0)
                archivedParams.Add($"maxPricePerHour={archivedMaxPrice}");
            if (archivedEquipmentIds != null)
                foreach (var eqId in archivedEquipmentIds)
                    archivedParams.Add($"equipmentIds={eqId}");

            var archivedUrl = "api/rooms/archived" + (archivedParams.Count > 0 ? "?" + string.Join("&", archivedParams) : "");
            var archivedResponse = await client.GetAsync(archivedUrl);
            var allArchivedRooms = archivedResponse.IsSuccessStatusCode
                ? await archivedResponse.Content.ReadFromJsonAsync<List<RoomDto>>(JsonOptions) ?? new()
                : new List<RoomDto>();

            const int archivedPageSize = 10;
            var archivedPageSafe = archivedPage < 1 ? 1 : archivedPage;
            var archivedPaged = new PagedResultDto<RoomDto>(
                allArchivedRooms.Skip((archivedPageSafe - 1) * archivedPageSize).Take(archivedPageSize).ToList(),
                archivedPageSafe,
                archivedPageSize,
                allArchivedRooms.Count);

            ViewData["Search"] = search;
            ViewData["FloorId"] = floorId;
            ViewData["MinCapacity"] = minCapacity;
            ViewData["MaxCapacity"] = maxCapacity;
            ViewData["Tier"] = tier;
            ViewData["MinPrice"] = minPrice;
            ViewData["MaxPrice"] = maxPrice;
            ViewData["SelectedEquipmentIds"] = equipmentIds?.ToList() ?? new List<long>();

            ViewData["ArchivedSearch"] = archivedSearch;
            ViewData["ArchivedFloorId"] = archivedFloorId;
            ViewData["ArchivedMinCapacity"] = archivedMinCapacity;
            ViewData["ArchivedMaxCapacity"] = archivedMaxCapacity;
            ViewData["ArchivedTier"] = archivedTier;
            ViewData["ArchivedMinPrice"] = archivedMinPrice;
            ViewData["ArchivedMaxPrice"] = archivedMaxPrice;
            ViewData["ArchivedSelectedEquipmentIds"] = archivedEquipmentIds?.ToList() ?? new List<long>();

            ViewData["Floors"] = floors;
            ViewData["AvailableEquipment"] = availableEquipment;
            ViewData["ArchivedRooms"] = archivedPaged;

            return View(result);
        }

        [HttpGet]
        public async Task<IActionResult> ActiveRooms(
            string? search,
            long? floorId,
            int? minCapacity,
            int? maxCapacity,
            RoomTier? tier,
            decimal? minPrice,
            decimal? maxPrice,
            long[]? equipmentIds,
            int page = 1)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var url = $"api/rooms?page={page}&pageSize=10";
            if (!string.IsNullOrWhiteSpace(search))
                url += $"&search={Uri.EscapeDataString(search)}";
            if (floorId is > 0)
                url += $"&floorId={floorId}";
            if (minCapacity is > 0)
                url += $"&minCapacity={minCapacity}";
            if (maxCapacity is > 0)
                url += $"&maxCapacity={maxCapacity}";
            if (tier.HasValue)
                url += $"&tier={(int)tier.Value}";
            if (minPrice is > 0)
                url += $"&minPricePerHour={minPrice}";
            if (maxPrice is > 0)
                url += $"&maxPricePerHour={maxPrice}";
            if (equipmentIds != null)
                foreach (var eqId in equipmentIds)
                    url += $"&equipmentIds={eqId}";

            var response = await client.GetAsync(url);
            PagedResultDto<RoomDto> result;

            if (!response.IsSuccessStatusCode)
            {
                TempData["Error"] = "Otaqlar yüklənərkən xəta baş verdi.";
                result = new PagedResultDto<RoomDto>(new List<RoomDto>(), 1, 10, 0);
            }
            else
            {
                result = await response.Content.ReadFromJsonAsync<PagedResultDto<RoomDto>>(JsonOptions)
                          ?? new PagedResultDto<RoomDto>(new List<RoomDto>(), 1, 10, 0);
            }

            var floorsResponse = await client.GetAsync("api/floors?pageSize=1000");
            var floors = floorsResponse.IsSuccessStatusCode
                ? (await floorsResponse.Content.ReadFromJsonAsync<PagedResultDto<FloorDto>>(JsonOptions))?.Items ?? new()
                : new List<FloorDto>();

            var equipmentResponse = await client.GetAsync("api/equipment?pageSize=1000");
            var availableEquipment = equipmentResponse.IsSuccessStatusCode
                ? (await equipmentResponse.Content.ReadFromJsonAsync<PagedResultDto<EquipmentDto>>(JsonOptions))?.Items ?? new()
                : new List<EquipmentDto>();

            ViewData["Search"] = search;
            ViewData["FloorId"] = floorId;
            ViewData["MinCapacity"] = minCapacity;
            ViewData["MaxCapacity"] = maxCapacity;
            ViewData["Tier"] = tier;
            ViewData["MinPrice"] = minPrice;
            ViewData["MaxPrice"] = maxPrice;
            ViewData["SelectedEquipmentIds"] = equipmentIds?.ToList() ?? new List<long>();
            ViewData["Floors"] = floors;
            ViewData["AvailableEquipment"] = availableEquipment;

            return View(result);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var vm = new RoomFormVM();
            await LoadFormOptionsAsync(vm);
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Create(RoomFormVM model)
        {
            if (!ModelState.IsValid)
            {
                await LoadFormOptionsAsync(model);
                return View(model);
            }

            if (model.Photos != null && model.Photos.Count > MaxPhotosPerRoom)
            {
                ModelState.AddModelError(nameof(model.Photos), $"Maksimum {MaxPhotosPerRoom} şəkil yükləyə bilərsiniz.");
                await LoadFormOptionsAsync(model);
                return View(model);
            }

            if (model.Photos != null && !ValidatePhotos(model.Photos, nameof(model.Photos)))
            {
                await LoadFormOptionsAsync(model);
                return View(model);
            }

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.PostAsJsonAsync("api/rooms", new
            {
                Name = model.Name,
                Capacity = model.Capacity,
                FloorId = model.FloorId,
                EquipmentIds = model.SelectedEquipmentIds,
                Tier = model.Tier
            });

            if (!response.IsSuccessStatusCode)
            {
                await AddApiErrorAsync(response);
                await LoadFormOptionsAsync(model);
                return View(model);
            }

            var created = await response.Content.ReadFromJsonAsync<RoomDto>(JsonOptions);

            if (model.Photos != null && model.Photos.Count > 0 && created != null)
            {
                var photoResponse = await client.PostPhotosAsync($"api/rooms/{created.Id}/photos", model.Photos);
                if (!photoResponse.IsSuccessStatusCode)
                    TempData["Error"] = "Otaq yaradıldı, lakin şəkillər yüklənmədi — redaktə edərək yenidən cəhd edin.";
            }

            TempData["Success"] ??= "Otaq uğurla əlavə olundu.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(long id)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.GetAsync($"api/rooms/{id}");

            if (!response.IsSuccessStatusCode)
            {
                TempData["Error"] = "Otaq tapılmadı.";
                return RedirectToAction(nameof(Index));
            }

            var room = await response.Content.ReadFromJsonAsync<RoomDto>(JsonOptions);
            if (room is null)
            {
                TempData["Error"] = "Otaq tapılmadı.";
                return RedirectToAction(nameof(Index));
            }

            var vm = new RoomFormVM
            {
                Id = room.Id,
                Name = room.Name,
                Capacity = room.Capacity,
                FloorId = room.FloorId,
                SelectedEquipmentIds = room.Equipment.Select(e => e.Id).ToList(),
                Tier = room.Tier,
                ExistingPhotos = room.Photos
            };

            await LoadFormOptionsAsync(vm);
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(long id, RoomFormVM model)
        {
            if (!ModelState.IsValid)
            {
                await LoadFormOptionsAsync(model);
                return View(model);
            }

            var newPhotoCount = model.Photos?.Count ?? 0;
            if (model.ExistingPhotos.Count + newPhotoCount > MaxPhotosPerRoom)
            {
                ModelState.AddModelError(nameof(model.Photos),
                    $"Bir otaq üçün maksimum {MaxPhotosPerRoom} şəkil ola bilər (hazırda {model.ExistingPhotos.Count} var).");
                await LoadFormOptionsAsync(model);
                return View(model);
            }

            if (model.Photos != null && !ValidatePhotos(model.Photos, nameof(model.Photos)))
            {
                await LoadFormOptionsAsync(model);
                return View(model);
            }

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.PutAsJsonAsync($"api/rooms/{id}", new
            {
                Name = model.Name,
                Capacity = model.Capacity,
                FloorId = model.FloorId,
                EquipmentIds = model.SelectedEquipmentIds,
                Tier = model.Tier
            });

            if (!response.IsSuccessStatusCode)
            {
                await AddApiErrorAsync(response);
                await LoadFormOptionsAsync(model);
                return View(model);
            }

            if (model.Photos != null && model.Photos.Count > 0)
            {
                var photoResponse = await client.PostPhotosAsync($"api/rooms/{id}/photos", model.Photos);
                if (!photoResponse.IsSuccessStatusCode)
                    TempData["Error"] = "Məlumatlar yeniləndi, lakin yeni şəkillər yüklənmədi.";
            }

            TempData["Success"] ??= "Otaq uğurla yeniləndi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(long id)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.DeleteAsync($"api/rooms/{id}");

            if (!response.IsSuccessStatusCode)
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Otaq silinərkən xəta baş verdi.";
            else
                TempData["Success"] = "Otaq silindi.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Restore(long id)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.PutAsync($"api/rooms/{id}/restore", null);

            if (!response.IsSuccessStatusCode)
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Otaq aktivləşdirilərkən xəta baş verdi.";
            else
                TempData["Success"] = "Otaq yenidən aktivləşdirildi.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> DeletePhoto(long id, long photoId)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.DeleteAsync($"api/rooms/{id}/photos/{photoId}");

            if (!response.IsSuccessStatusCode)
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Şəkil silinərkən xəta baş verdi.";
            else
                TempData["Success"] = "Şəkil silindi.";

            return RedirectToAction(nameof(Edit), new { id });
        }

        [HttpPost]
        public async Task<IActionResult> SetMainPhoto(long id, long photoId)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.PutAsync($"api/rooms/{id}/photos/{photoId}/main", null);

            if (!response.IsSuccessStatusCode)
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Əsas şəkil təyin edilərkən xəta baş verdi.";
            else
                TempData["Success"] = "Əsas şəkil dəyişdirildi.";

            return RedirectToAction(nameof(Edit), new { id });
        }

        private async Task LoadFormOptionsAsync(RoomFormVM vm)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var floorsResponse = await client.GetAsync("api/floors?pageSize=1000");
            vm.AvailableFloors = floorsResponse.IsSuccessStatusCode
                ? (await floorsResponse.Content.ReadFromJsonAsync<PagedResultDto<FloorDto>>(JsonOptions))?.Items ?? new()
                : new();

            var equipmentResponse = await client.GetAsync("api/equipment?pageSize=1000");
            vm.AvailableEquipment = equipmentResponse.IsSuccessStatusCode
                ? (await equipmentResponse.Content.ReadFromJsonAsync<PagedResultDto<EquipmentDto>>(JsonOptions))?.Items ?? new()
                : new List<EquipmentDto>();
        }

        private bool ValidatePhotos(List<IFormFile> photos, string fieldName)
        {
            foreach (var photo in photos)
            {
                if (!photo.ValidateSize(FileSize.MB, MaxPhotoSizeMb))
                {
                    ModelState.AddModelError(fieldName, $"\"{photo.FileName}\" {MaxPhotoSizeMb}MB-dan böyükdür.");
                    return false;
                }

                if (!photo.ValidateType("image"))
                {
                    ModelState.AddModelError(fieldName, $"\"{photo.FileName}\" şəkil faylı deyil (jpg, png, webp qəbul olunur).");
                    return false;
                }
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
            catch (JsonException)
            {
                return null;
            }
        }
    }
}