using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.ViewModels.Coworking;
using MeetingRoomSystem.Web.ViewModels.Rooms;

namespace MeetingRoomSystem.Web.Controllers
{
    [Authorize]
    public class CoworkingController : Controller
    {
        private const int MaxStartOffsetDays = 60;

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku");

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<CoworkingController> _logger;

        public CoworkingController(IHttpClientFactory httpClientFactory, ILogger<CoworkingController> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Subscribe(int plan = 12, string? start = null)
        {
            if (User.IsInRole("Admin"))
                return RedirectToAction("Index", "Bookings", new { area = "Admin" });

            var model = await BuildAsync(plan, null);
            if (model == null)
                return Redirect("/Rooms?type=Coworking");

            if (DateTime.TryParseExact(start, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var s0)
                && string.CompareOrdinal(s0.ToString("yyyy-MM-dd"), model.MinDate) >= 0
                && string.CompareOrdinal(s0.ToString("yyyy-MM-dd"), model.MaxDate) <= 0)
            {
                model.StartDate = s0.ToString("yyyy-MM-dd");
            }

            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken, ActionName("Subscribe")]
        public async Task<IActionResult> SubscribePost(int months, string? startDate)
        {
            if (User.IsInRole("Admin"))
                return RedirectToAction("Index", "Bookings", new { area = "Admin" });

            var model = await BuildAsync(months, startDate);
            if (model == null)
                return Redirect("/Rooms?type=Coworking");

            if (RoomsIndexVM.CoworkingPlans.All(p => p.Months != months))
            {
                model.Error = "Abunəlik planını seçin.";
                return View(model);
            }

            if (!DateTime.TryParseExact(startDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
            {
                model.Error = "Başlama tarixini düzgün seçin.";
                return View(model);
            }

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            HttpResponseMessage response;
            try
            {
                response = await client.PostAsJsonAsync("api/coworking/subscribe",
                    new { roomId = model.Room.Id, months, startDate = start }, JsonOptions);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogError(ex, "Abunəlik üçün Api-yə qoşulmaq alınmadı.");
                model.Error = "Server əlçatan deyil. Bir az sonra yenidən cəhd edin.";
                return View(model);
            }

            if (!response.IsSuccessStatusCode)
            {
                model.Error = await TryReadErrorAsync(response) ?? "Abunəlik yaradıla bilmədi. Bir az sonra yenidən cəhd edin.";
                return View(model);
            }

            var created = await response.Content.ReadFromJsonAsync<BookingDto>(JsonOptions);
            return RedirectToAction("Sent", "Booking", new { id = created?.Id ?? 0 });
        }

        private async Task<CoworkingSubscribeVM?> BuildAsync(int months, string? startDate)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            PublicRoomDto? room = null;
            try
            {
                var response = await client.GetAsync("api/public/rooms?type=Coworking&pageSize=1");
                if (response.IsSuccessStatusCode)
                {
                    var paged = await response.Content.ReadFromJsonAsync<PagedResultDto<PublicRoomDto>>(JsonOptions);
                    room = paged?.Items.FirstOrDefault();
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogError(ex, "Coworking məkanını yükləmək alınmadı.");
            }

            if (room == null) return null;

            var today = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone).Date;
            return new CoworkingSubscribeVM
            {
                Room = room,
                Months = RoomsIndexVM.CoworkingPlans.Any(p => p.Months == months) ? months : 12,
                StartDate = string.IsNullOrWhiteSpace(startDate) ? today.ToString("yyyy-MM-dd") : startDate,
                MinDate = today.ToString("yyyy-MM-dd"),
                MaxDate = today.AddDays(MaxStartOffsetDays).ToString("yyyy-MM-dd"),
            };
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
