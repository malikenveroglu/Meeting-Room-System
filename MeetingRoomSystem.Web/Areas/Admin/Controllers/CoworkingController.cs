using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities;
using MeetingRoomSystem.Web.Utilities.Enums;
using MeetingRoomSystem.Web.Utilities.Extensions;
using MeetingRoomSystem.Web.ViewModels.Admin.Coworking;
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
    public class CoworkingController : Controller
    {
        private const int RequiredPhotos = 4;
        private const int MaxPhotoSizeMb = 5;
        private const int CoworkingFlag = 1 << ((int)RoomType.Coworking - 1);

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly IHttpClientFactory _httpClientFactory;

        public CoworkingController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? filter)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var space = await GetSpaceAsync(client);
            var vm = new CoworkingIndexVM { Space = space, Filter = filter ?? "all" };

            if (space != null)
            {
                var response = await client.GetAsync($"api/bookings?roomId={space.Id}&pageSize=100");
                if (response.IsSuccessStatusCode)
                {
                    var paged = await response.Content.ReadFromJsonAsync<PagedResultDto<BookingDto>>(JsonOptions);
                    var all = (paged?.Items ?? new List<BookingDto>())
                        .Where(BookingDisplay.IsCoworkingSubscription)
                        .ToList();

                    var now = BookingDisplay.UtcToBaku(DateTime.UtcNow);
                    bool Running(BookingDto b) =>
                        b.Status == BookingStatus.Confirmed && b.StartTime <= now && b.EndTime > now;
                    bool Upcoming(BookingDto b) =>
                        b.Status == BookingStatus.Confirmed && b.StartTime > now;

                    vm.TotalCount = all.Count;
                    vm.ActiveCount = all.Count(Running);
                    vm.UpcomingCount = all.Count(Upcoming);
                    vm.PendingCount = all.Count(b => b.Status == BookingStatus.Pending);
                    vm.AwaitingPaymentCount = all.Count(b => b.Status == BookingStatus.AwaitingPayment);

                    vm.Filters = new List<CoworkingFilterVM>
                    {
                        new("all", "Hamısı", vm.TotalCount),
                        new("active", "Aktiv", vm.ActiveCount),
                        new("upcoming", "Başlayacaq", vm.UpcomingCount),
                        new("pending", "Təsdiq gözləyir", vm.PendingCount),
                        new("awaiting", "Ödəniş gözləyir", vm.AwaitingPaymentCount),
                        new("ended", "Bitib", -1),
                        new("closed", "Ləğv/rədd", -1),
                    };

                    vm.Subscriptions = vm.Filter switch
                    {
                        "active" => all.Where(Running).ToList(),
                        "upcoming" => all.Where(Upcoming).ToList(),
                        "pending" => all.Where(b => b.Status == BookingStatus.Pending).ToList(),
                        "awaiting" => all.Where(b => b.Status == BookingStatus.AwaitingPayment).ToList(),
                        "ended" => all.Where(b => b.Status == BookingStatus.Confirmed && b.EndTime <= now).ToList(),
                        "closed" => all.Where(b => b.Status is BookingStatus.Cancelled or BookingStatus.Rejected or BookingStatus.PaymentExpired).ToList(),
                        _ => all,
                    };
                }
            }

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> CancelSubscription(long id, string? reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "Ləğv səbəbi tələb olunur.";
                return RedirectToAction(nameof(Index));
            }

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.DeleteAsync($"api/bookings/{id}?reason={Uri.EscapeDataString(reason.Trim())}");

            if (!response.IsSuccessStatusCode)
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Abunəlik ləğv edilərkən xəta baş verdi.";
            else
                TempData["Success"] = "Abunəlik ləğv edildi.";

            return RedirectToAction(nameof(Index));
        }

        /// <summary>Resepşn üçün: QR kodun nişanını və ya tam linkini yapışdırıb yoxlama səhifəsini açmaq.</summary>
        [HttpPost]
        public IActionResult Check(string? code)
        {
            var token = (code ?? string.Empty).Trim();

            var marker = token.IndexOf("/Qr/", StringComparison.OrdinalIgnoreCase);
            if (marker >= 0) token = token[(marker + 4)..];

            var cut = token.IndexOfAny(new[] { '/', '?', '#' });
            if (cut >= 0) token = token[..cut];

            if (token.Length == 0 || token.Length > 64 || !token.Contains('.'))
            {
                TempData["Error"] = "QR kodu və ya linki düzgün daxil edin.";
                return RedirectToAction(nameof(Index));
            }

            return Redirect("/Qr/" + Uri.EscapeDataString(token));
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            if (await GetSpaceAsync(client) != null)
            {
                TempData["Error"] = "Coworking məkanı artıq yaradılıb.";
                return RedirectToAction(nameof(Index));
            }

            var vm = new RoomFormVM { Type = RoomType.Coworking, Tier = RoomTier.Standard };
            await LoadFormOptionsAsync(vm);
            // Coworking üçün standart avadanlıqlar əvvəlcədən işarələnir.
            vm.SelectedEquipmentIds = vm.AvailableEquipment
                .Where(e => (e.DefaultRoomTypes & CoworkingFlag) != 0)
                .Select(e => e.Id)
                .ToList();
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Create(RoomFormVM model)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            if (await GetSpaceAsync(client) != null)
            {
                TempData["Error"] = "Coworking məkanı artıq yaradılıb.";
                return RedirectToAction(nameof(Index));
            }

            model.Type = RoomType.Coworking;
            model.Tier = RoomTier.Standard;

            var photoCount = model.Photos?.Count ?? 0;
            if (photoCount != RequiredPhotos)
            {
                ModelState.AddModelError(nameof(model.Photos),
                    photoCount == 0
                        ? "Şəkil yüklənməlidir. Seçdiyiniz 1-ci şəkil əsas olacaq."
                        : $"Dəqiq {RequiredPhotos} şəkil seçməlisiniz (seçilən: {photoCount}).");
            }
            else
            {
                ValidatePhotos(model.Photos!, nameof(model.Photos));
            }

            if (!ModelState.IsValid)
            {
                await LoadFormOptionsAsync(model);
                return View(model);
            }

            var response = await client.PostRoomWithPhotosAsync(
                "api/rooms",
                model.Name,
                model.Capacity,
                model.FloorId,
                RoomTier.Standard.ToString(),
                RoomType.Coworking.ToString(),
                model.SelectedEquipmentIds,
                model.Photos!);

            if (!response.IsSuccessStatusCode)
            {
                await AddApiErrorAsync(response);
                await LoadFormOptionsAsync(model);
                return View(model);
            }

            TempData["Success"] = "Coworking məkanı yaradıldı.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var space = await GetSpaceAsync(client);
            if (space == null)
            {
                TempData["Error"] = "Coworking məkanı hələ yaradılmayıb.";
                return RedirectToAction(nameof(Index));
            }

            var vm = new RoomFormVM
            {
                Id = space.Id,
                Name = space.Name,
                Capacity = space.Capacity,
                FloorId = space.FloorId,
                SelectedEquipmentIds = space.Equipment.Select(e => e.Id).ToList(),
                Type = RoomType.Coworking,
                Tier = space.Tier,
                ExistingPhotos = space.Photos
            };

            await LoadFormOptionsAsync(vm);
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(RoomFormVM model)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var space = await GetSpaceAsync(client);
            if (space == null)
            {
                TempData["Error"] = "Coworking məkanı hələ yaradılmayıb.";
                return RedirectToAction(nameof(Index));
            }

            model.Id = space.Id;
            model.Type = RoomType.Coworking;
            model.Tier = space.Tier;
            model.ExistingPhotos = space.Photos;

            if (!ModelState.IsValid)
            {
                await LoadFormOptionsAsync(model);
                return View(model);
            }

            var response = await client.PutAsJsonAsync($"api/rooms/{space.Id}", new
            {
                Name = model.Name,
                Capacity = model.Capacity,
                FloorId = model.FloorId,
                EquipmentIds = model.SelectedEquipmentIds
            });

            if (!response.IsSuccessStatusCode)
            {
                await AddApiErrorAsync(response);
                await LoadFormOptionsAsync(model);
                return View(model);
            }

            TempData["Success"] = "Coworking məlumatları yeniləndi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ReplacePhoto(long photoId, IFormFile photo)
        {
            if (photo == null || photo.Length == 0)
            {
                TempData["Error"] = "Şəkil seçilməyib.";
                return RedirectToAction(nameof(Edit));
            }

            if (!ValidatePhotos(new List<IFormFile> { photo }, "photo"))
            {
                TempData["Error"] = string.Join(" ",
                    ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                return RedirectToAction(nameof(Edit));
            }

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var space = await GetSpaceAsync(client);
            if (space == null)
                return RedirectToAction(nameof(Index));

            var response = await client.PutPhotoAsync($"api/rooms/{space.Id}/photos/{photoId}", photo);
            if (!response.IsSuccessStatusCode)
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Şəkil dəyişdirilərkən xəta baş verdi.";
            else
                TempData["Success"] = "Şəkil dəyişdirildi.";

            return RedirectToAction(nameof(Edit));
        }

        [HttpPost]
        public async Task<IActionResult> SetMainPhoto(long photoId)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var space = await GetSpaceAsync(client);
            if (space == null)
                return RedirectToAction(nameof(Index));

            var response = await client.PutAsync($"api/rooms/{space.Id}/photos/{photoId}/main", null);
            if (!response.IsSuccessStatusCode)
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Əsas şəkil təyin edilərkən xəta baş verdi.";
            else
                TempData["Success"] = "Əsas şəkil dəyişdirildi.";

            return RedirectToAction(nameof(Edit));
        }

        private static async Task<RoomDto?> GetSpaceAsync(HttpClient client)
        {
            var response = await client.GetAsync("api/rooms?type=Coworking&pageSize=1");
            if (!response.IsSuccessStatusCode)
                return null;

            var paged = await response.Content.ReadFromJsonAsync<PagedResultDto<RoomDto>>(JsonOptions);
            return paged?.Items.FirstOrDefault();
        }

        private async Task LoadFormOptionsAsync(RoomFormVM vm)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var floorsResponse = await client.GetAsync("api/floors?pageSize=1000");
            vm.AvailableFloors = floorsResponse.IsSuccessStatusCode
                ? (await floorsResponse.Content.ReadFromJsonAsync<PagedResultDto<FloorDto>>(JsonOptions))?.Items ?? new()
                : new List<FloorDto>();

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

        private static async Task<string?> TryReadErrorAsync(HttpResponseMessage response)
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
