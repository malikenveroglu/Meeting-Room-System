using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities;
using MeetingRoomSystem.Web.Utilities.Enums;
using MeetingRoomSystem.Web.Utilities.Extensions;
using MeetingRoomSystem.Web.ViewModels.Admin.Events;

namespace MeetingRoomSystem.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class EventsController : Controller
    {
        private const int PageSize = 15;
        private const string ServerUnavailable = "Server hazırda əlçatan deyil. Bir az sonra yenidən cəhd edin.";

        public static readonly string[] Categories = { "Brifinq", "Panel", "Master-klas", "Seminar", "Digər" };

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<EventsController> _logger;

        public EventsController(IHttpClientFactory httpClientFactory, ILogger<EventsController> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        // ---------- Siyahı ----------

        [HttpGet]
        public async Task<IActionResult> Index(string? search, string? status, DateTime? dateFrom, DateTime? dateTo, int page = 1)
        {
            if (page < 1) page = 1;

            var qs = new List<string> { $"page={page}", $"pageSize={PageSize}" };
            if (!string.IsNullOrWhiteSpace(search)) qs.Add($"search={Uri.EscapeDataString(search.Trim())}");
            if (!string.IsNullOrWhiteSpace(status)) qs.Add($"status={Uri.EscapeDataString(status)}");
            if (dateFrom.HasValue) qs.Add($"from={Uri.EscapeDataString(dateFrom.Value.ToString("yyyy-MM-ddTHH:mm:ss"))}");
            if (dateTo.HasValue) qs.Add($"to={Uri.EscapeDataString(dateTo.Value.ToEndOfDayParam())}");

            var vm = new EventListVM { Search = search, Status = status, DateFrom = dateFrom, DateTo = dateTo, Page = page };

            var (result, error) = await GetAsync<AdminEventListDto>("api/events/admin?" + string.Join("&", qs));
            if (result != null) vm.Result = result;
            else TempData["Error"] = error ?? "Tədbirlər yüklənmədi.";

            return View(vm);
        }

        // ---------- Yaratma ----------

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var start = BakuTime.Today.AddDays(14).AddHours(18);
            var vm = new EventFormVM { StartTime = start, EndTime = start.AddHours(2), Categories = Categories };
            await FillHallsAsync(vm);
            return View("Form", vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EventFormVM vm)
        {
            vm.Categories = Categories;
            await FillHallsAsync(vm);

            if (!TryBuildRequest(vm, out var request) || !ModelState.IsValid)
                return View("Form", vm);

            HttpResponseMessage response;
            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                response = await client.PostAsJsonAsync("api/events/admin", request, JsonOptions);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogError(ex, "Tədbir yaratmaq üçün Api-yə qoşulmaq alınmadı.");
                ModelState.AddModelError(string.Empty, ServerUnavailable);
                return View("Form", vm);
            }

            if (!response.IsSuccessStatusCode)
            {
                ModelState.AddModelError(string.Empty, await TryReadErrorAsync(response) ?? "Tədbir yaradıla bilmədi.");
                return View("Form", vm);
            }

            var created = await response.Content.ReadFromJsonAsync<AdminEventDetailsDto>(JsonOptions);
            if (created == null)
            {
                TempData["Error"] = "Tədbir yaradıldı, amma cavab oxunmadı. Siyahıdan yoxlayın.";
                return RedirectToAction(nameof(Index), new { area = "Admin" });
            }

            var imageNote = await ApplyImageAsync(created.Id, vm);
            TempData["Success"] = $"Tədbir {created.Code} yaradıldı." + (request.Publish ? " Dərc olundu." : " Qaralama kimi saxlanıldı.");
            if (imageNote != null) TempData["Error"] = imageNote;

            return RedirectToAction(nameof(Details), new { area = "Admin", id = created.Id });
        }

        // ---------- Redaktə ----------

        [HttpGet]
        public async Task<IActionResult> Edit(long id)
        {
            var (ev, error) = await GetAsync<AdminEventDetailsDto>($"api/events/admin/{id}");
            if (ev == null)
            {
                TempData["Error"] = error ?? "Tədbir tapılmadı.";
                return RedirectToAction(nameof(Index), new { area = "Admin" });
            }

            if (ev.Status == "Cancelled")
            {
                TempData["Error"] = "Ləğv edilmiş tədbir dəyişdirilə bilməz.";
                return RedirectToAction(nameof(Details), new { area = "Admin", id });
            }

            var vm = new EventFormVM
            {
                Id = ev.Id,
                Code = ev.Code,
                Title = ev.Title,
                Category = ev.Category,
                Description = ev.Description,
                ProgramText = ev.ProgramText,
                SpeakerName = ev.SpeakerName,
                SpeakerTitle = ev.SpeakerTitle,
                SpeakerBio = ev.SpeakerBio,
                OrganizerName = ev.OrganizerName,
                OrganizerContact = ev.OrganizerContact,
                RoomId = ev.RoomId,
                StartTime = ev.StartTime,
                EndTime = ev.EndTime,
                Capacity = ev.Capacity,
                RowCategories = ev.RowCategories,
                VipPrice = Money(ev.VipPrice),
                PremiumPrice = Money(ev.PremiumPrice),
                StandardPrice = Money(ev.StandardPrice),
                OrganizerSharePercent = ev.OrganizerSharePercent,
                Publish = ev.Status == "Published",
                ImageUrl = ev.ImageUrl,
                HasSales = ev.HasSales,
                Categories = Categories,
            };
            await FillHallsAsync(vm);
            return View("Form", vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, EventFormVM vm)
        {
            vm.Id = id;
            vm.Categories = Categories;
            await FillHallsAsync(vm);

            if (!TryBuildRequest(vm, out var request) || !ModelState.IsValid)
            {
                await FillFormInfoAsync(vm);
                return View("Form", vm);
            }

            HttpResponseMessage response;
            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                response = await client.PutAsJsonAsync($"api/events/admin/{id}", request, JsonOptions);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogError(ex, "Tədbiri yeniləmək üçün Api-yə qoşulmaq alınmadı.");
                ModelState.AddModelError(string.Empty, ServerUnavailable);
                await FillFormInfoAsync(vm);
                return View("Form", vm);
            }

            if (!response.IsSuccessStatusCode)
            {
                ModelState.AddModelError(string.Empty, await TryReadErrorAsync(response) ?? "Tədbir yenilənə bilmədi.");
                await FillFormInfoAsync(vm);
                return View("Form", vm);
            }

            var imageNote = await ApplyImageAsync(id, vm);
            TempData["Success"] = "Tədbir yeniləndi.";
            if (imageNote != null) TempData["Error"] = imageNote;

            return RedirectToAction(nameof(Details), new { area = "Admin", id });
        }

        // ---------- Detallar ----------

        [HttpGet]
        public async Task<IActionResult> Details(long id)
        {
            var (ev, error) = await GetAsync<AdminEventDetailsDto>($"api/events/admin/{id}");
            if (ev == null)
            {
                TempData["Error"] = error ?? "Tədbir tapılmadı.";
                return RedirectToAction(nameof(Index), new { area = "Admin" });
            }

            return View(new EventAdminDetailsVM { Event = ev });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(long id, string? reason)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                var response = await client.PostAsJsonAsync($"api/events/admin/{id}/cancel", new { Reason = reason }, JsonOptions);

                if (response.IsSuccessStatusCode)
                    TempData["Success"] = "Tədbir ləğv edildi. Satılmış biletlərə ödəniş qaytarılır və alıcılara e-poçt göndərilir.";
                else
                    TempData["Error"] = await TryReadErrorAsync(response) ?? "Tədbir ləğv edilə bilmədi.";
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                TempData["Error"] = ServerUnavailable;
            }

            return RedirectToAction(nameof(Details), new { area = "Admin", id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveImage(long id)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                var response = await client.DeleteAsync($"api/events/admin/{id}/image");
                TempData[response.IsSuccessStatusCode ? "Success" : "Error"] =
                    response.IsSuccessStatusCode ? "Şəkil silindi." : (await TryReadErrorAsync(response) ?? "Şəkil silinmədi.");
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                TempData["Error"] = ServerUnavailable;
            }

            return RedirectToAction(nameof(Edit), new { area = "Admin", id });
        }

        // ---------- Check-in ----------

        [HttpGet]
        public async Task<IActionResult> CheckIn(long id)
        {
            var (ev, error) = await GetAsync<AdminEventDetailsDto>($"api/events/admin/{id}");
            if (ev == null)
            {
                TempData["Error"] = error ?? "Tədbir tapılmadı.";
                return RedirectToAction(nameof(Index), new { area = "Admin" });
            }

            return View(new EventCheckInVM { Event = ev });
        }

        /// <summary>Skaner və ya əl ilə daxil edilmiş QR üçün: JSON qaytarır.</summary>
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckInScan(long id, string? token, long? ticketId)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                var response = await client.PostAsJsonAsync(
                    $"api/events/admin/{id}/check-in", new { Token = token, TicketId = ticketId }, JsonOptions);

                if (!response.IsSuccessStatusCode)
                {
                    var message = await TryReadErrorAsync(response) ?? "Yoxlama alınmadı.";
                    return Json(new { state = "error", message });
                }

                var result = await response.Content.ReadFromJsonAsync<EventCheckInResultDto>(JsonOptions);
                if (result == null) return Json(new { state = "error", message = "Cavab oxunmadı." });

                return Json(new
                {
                    state = result.State,
                    message = result.Message,
                    ticketNo = result.TicketNo,
                    seat = result.SeatLabel,
                    category = result.Category,
                    holder = result.HolderName,
                    checkedInAt = result.CheckedInAt.HasValue ? EventDisplay.ToBaku(result.CheckedInAt.Value).ToString("dd.MM.yyyy HH:mm") : null,
                });
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogError(ex, "Check-in üçün Api-yə qoşulmaq alınmadı.");
                return Json(new { state = "error", message = ServerUnavailable });
            }
        }

        /// <summary>İştirakçı siyahısından əl ilə giriş.</summary>
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckInTicket(long id, long ticketId)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                var response = await client.PostAsJsonAsync(
                    $"api/events/admin/{id}/check-in", new { Token = (string?)null, TicketId = ticketId }, JsonOptions);

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<EventCheckInResultDto>(JsonOptions);
                    TempData[result?.State == "ok" ? "Success" : "Error"] = result?.Message ?? "Əməliyyat tamamlanmadı.";
                }
                else
                {
                    TempData["Error"] = await TryReadErrorAsync(response) ?? "Giriş qeyd edilmədi.";
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                TempData["Error"] = ServerUnavailable;
            }

            return RedirectToAction(nameof(Details), new { area = "Admin", id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UndoCheckIn(long id, long ticketId)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                var response = await client.PostAsync($"api/events/admin/{id}/tickets/{ticketId}/undo-check-in", null);
                TempData[response.IsSuccessStatusCode ? "Success" : "Error"] =
                    response.IsSuccessStatusCode ? "Giriş qeydi ləğv edildi." : (await TryReadErrorAsync(response) ?? "Giriş qeydi ləğv edilmədi.");
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                TempData["Error"] = ServerUnavailable;
            }

            return RedirectToAction(nameof(Details), new { area = "Admin", id });
        }

        // ---------- İxrac ----------

        [HttpGet]
        public async Task<IActionResult> Attendees(long id)
        {
            var (ev, error) = await GetAsync<AdminEventDetailsDto>($"api/events/admin/{id}");
            if (ev == null)
            {
                TempData["Error"] = error ?? "Tədbir tapılmadı.";
                return RedirectToAction(nameof(Index), new { area = "Admin" });
            }

            var sb = new StringBuilder();
            sb.AppendLine("Bilet №;Yer;Kateqoriya;Bilet sahibi;Alıcı;E-poçt;Qiymət;Status;Giriş vaxtı;Sifariş №");
            foreach (var a in ev.Attendees)
            {
                sb.AppendLine(string.Join(';',
                    Csv(a.TicketNo), Csv(a.SeatLabel), Csv(a.Category), Csv(a.HolderName), Csv(a.BuyerName), Csv(a.BuyerEmail),
                    a.Price.ToString("0.00", CultureInfo.InvariantCulture),
                    a.Status == "Paid" ? "Ödənilib" : "Ləğv edilib",
                    a.CheckedInAt.HasValue ? EventDisplay.ToBaku(a.CheckedInAt.Value).ToString("dd.MM.yyyy HH:mm") : "",
                    a.OrderId));
            }

            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(bytes, "text/csv; charset=utf-8", $"{ev.Code}-istirakcilar.csv");
        }

        // ---------- Köməkçilər ----------

        private static string Csv(string? value)
        {
            var v = (value ?? string.Empty).Replace("\r", " ").Replace("\n", " ");
            // Excel-də düstur kimi işləməsin
            if (v.Length > 0 && "=+-@".Contains(v[0])) v = "'" + v;
            return "\"" + v.Replace("\"", "\"\"") + "\"";
        }

        private static string Money(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        private static bool TryParseMoney(string? text, out decimal value)
        {
            var t = (text ?? string.Empty).Trim().Replace(',', '.');
            if (t.Length == 0) { value = 0; return true; }
            return decimal.TryParse(t, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value) && value >= 0;
        }

        private bool TryBuildRequest(EventFormVM vm, out AdminSaveEventRequest request)
        {
            request = null!;

            if (!TryParseMoney(vm.VipPrice, out var vip)) ModelState.AddModelError(nameof(vm.VipPrice), "VIP qiyməti düzgün deyil.");
            if (!TryParseMoney(vm.PremiumPrice, out var premium)) ModelState.AddModelError(nameof(vm.PremiumPrice), "Premium qiyməti düzgün deyil.");
            if (!TryParseMoney(vm.StandardPrice, out var standard)) ModelState.AddModelError(nameof(vm.StandardPrice), "Standart qiyməti düzgün deyil.");

            if (vm.EndTime <= vm.StartTime)
                ModelState.AddModelError(nameof(vm.EndTime), "Bitmə vaxtı başlama vaxtından sonra olmalıdır.");

            if (!ModelState.IsValid) return false;

            request = new AdminSaveEventRequest(
                vm.Title.Trim(), vm.Category, vm.Description, vm.ProgramText,
                vm.SpeakerName.Trim(), vm.SpeakerTitle, vm.SpeakerBio, vm.OrganizerName.Trim(), vm.OrganizerContact,
                vm.RoomId, vm.StartTime, vm.EndTime, vm.Capacity, vm.RowCategories ?? string.Empty,
                vip, premium, standard, vm.OrganizerSharePercent, vm.Publish);
            return true;
        }

        private async Task FillHallsAsync(EventFormVM vm)
        {
            var (rooms, _) = await GetAsync<PagedResultDto<RoomDto>>("api/rooms?page=1&pageSize=1000");
            vm.Halls = (rooms?.Items ?? new List<RoomDto>())
                .Where(r => r.Type == RoomType.ConferenceHall)
                .OrderBy(r => r.Name)
                .Select(r => new EventHallOption(r.Id, r.Name, r.Capacity))
                .ToList();
        }

        /// <summary>Xətadan sonra formu yenidən göstərəndə şəkil və satış vəziyyəti itməsin.</summary>
        private async Task FillFormInfoAsync(EventFormVM vm)
        {
            if (!vm.Id.HasValue) return;
            var (ev, _) = await GetAsync<AdminEventDetailsDto>($"api/events/admin/{vm.Id.Value}");
            if (ev == null) return;
            vm.ImageUrl = ev.ImageUrl;
            vm.HasSales = ev.HasSales;
            vm.Code = ev.Code;
        }

        private async Task<string?> ApplyImageAsync(long id, EventFormVM vm)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");

                if (vm.Image is { Length: > 0 })
                {
                    using var content = new MultipartFormDataContent();
                    await using var stream = vm.Image.OpenReadStream();
                    using var file = new StreamContent(stream);
                    if (!string.IsNullOrEmpty(vm.Image.ContentType))
                        file.Headers.ContentType = MediaTypeHeaderValue.Parse(vm.Image.ContentType);
                    content.Add(file, "image", vm.Image.FileName);

                    var response = await client.PostAsync($"api/events/admin/{id}/image", content);
                    if (!response.IsSuccessStatusCode)
                        return "Tədbir saxlanıldı, amma şəkil yüklənmədi: " + (await TryReadErrorAsync(response) ?? "xəta baş verdi.");
                }
                else if (vm.RemoveImage)
                {
                    await client.DeleteAsync($"api/events/admin/{id}/image");
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                return "Tədbir saxlanıldı, amma şəkil yüklənmədi: server əlçatan deyil.";
            }

            return null;
        }

        private async Task<(T? Value, string? Error)> GetAsync<T>(string url) where T : class
        {
            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                var response = await client.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                    return (null, await TryReadErrorAsync(response));
                return (await response.Content.ReadFromJsonAsync<T>(JsonOptions), null);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or NotSupportedException)
            {
                _logger.LogError(ex, "Api sorğusu alınmadı: {Url}", url);
                return (null, ServerUnavailable);
            }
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
