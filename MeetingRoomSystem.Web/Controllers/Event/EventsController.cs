using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.ViewModels.Events;

namespace MeetingRoomSystem.Web.Controllers
{
    public class EventsController : Controller
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private const string ServerUnavailable = "Server hazırda əlçatan deyil. Bir az sonra yenidən cəhd edin.";

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<EventsController> _logger;

        public EventsController(IHttpClientFactory httpClientFactory, ILogger<EventsController> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }


        [AllowAnonymous]
        [HttpGet("/Events")]
        public async Task<IActionResult> Index()
        {
            var vm = new EventsIndexVM { IsAuthenticated = User.Identity?.IsAuthenticated == true };

            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                var response = await client.GetAsync("api/events");
                if (response.IsSuccessStatusCode)
                {
                    var all = await response.Content.ReadFromJsonAsync<List<EventCardDto>>(JsonOptions) ?? new List<EventCardDto>();
                    vm.Upcoming = all.Where(e => !e.IsPast).OrderBy(e => e.StartTime).ToList();
                    vm.Past = all.Where(e => e.IsPast).OrderByDescending(e => e.StartTime).Take(12).ToList();
                }
                else
                {
                    vm.LoadFailed = true;
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                vm.LoadFailed = true;
            }

            return View(vm);
        }

        [AllowAnonymous]
        [HttpGet("/Events/{id:long}")]
        public async Task<IActionResult> Details(long id)
        {
            var details = await GetJsonAsync<EventDetailsDto>($"api/events/{id}");
            if (details == null) return NotFound();

            return View(new EventDetailsVM
            {
                Event = details,
                IsAuthenticated = User.Identity?.IsAuthenticated == true,
                IsAdmin = User.IsInRole("Admin"),
            });
        }


        [Authorize]
        [HttpGet("/Events/{id:long}/Seats")]
        public async Task<IActionResult> Seats(long id)
        {
            if (User.IsInRole("Admin"))
            {
                TempData["EventNotice"] = "Admin hesabı ilə bilet alınmır. İstifadəçi hesabı ilə daxil olun.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var map = await GetJsonAsync<EventSeatMapDto>($"api/events/{id}/seats");
            if (map == null) return NotFound();

            if (!map.CanSell)
            {
                TempData["EventNotice"] = map.CannotSellReason ?? "Bu tədbir üçün bilet satışı mümkün deyil.";
                return RedirectToAction(nameof(Details), new { id });
            }

            return View(new EventSeatsVM { Map = map, FullName = User.Identity?.Name ?? "" });
        }

        [Authorize]
        [HttpPost("/Events/{id:long}/Order")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Order(long id, string[] seats, string[] holders)
        {
            if (User.IsInRole("Admin"))
                return RedirectToAction(nameof(Details), new { id });

            if (seats.Length == 0 || seats.Length != holders.Length)
            {
                TempData["EventError"] = "Yer seçin və hər biri üçün ad və soyad yazın.";
                return RedirectToAction(nameof(Seats), new { id });
            }

            var body = new
            {
                Seats = seats.Select((s, i) => new { Seat = s, HolderName = holders[i] }).ToList()
            };

            HttpResponseMessage response;
            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                response = await client.PostAsJsonAsync($"api/events/{id}/orders", body, JsonOptions);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogError(ex, "Bilet sifarişi üçün Api-yə qoşulmaq alınmadı.");
                TempData["EventError"] = ServerUnavailable;
                return RedirectToAction(nameof(Seats), new { id });
            }

            if (!response.IsSuccessStatusCode)
            {
                TempData["EventError"] = await TryReadErrorAsync(response) ?? "Sifariş yaradıla bilmədi.";
                return RedirectToAction(nameof(Seats), new { id });
            }

            var order = await response.Content.ReadFromJsonAsync<EventOrderDto>(JsonOptions);
            if (order == null)
            {
                TempData["EventError"] = "Sifariş yaradıla bilmədi.";
                return RedirectToAction(nameof(Seats), new { id });
            }

            return RedirectToAction(nameof(Checkout), new { orderId = order.Id });
        }


        [Authorize]
        [HttpGet("/Events/Checkout/{orderId:long}")]
        public async Task<IActionResult> Checkout(long orderId)
        {
            var order = await GetJsonAsync<EventOrderDto>($"api/events/orders/{orderId}");
            if (order == null) return RedirectToAction(nameof(Index));

            if (order.Status == "Paid")
                return RedirectToAction(nameof(Done), new { orderId });

            var due = DateTime.SpecifyKind(order.ExpiresAt, DateTimeKind.Utc);
            var secondsLeft = (int)Math.Max(0, (due - DateTime.UtcNow).TotalSeconds);

            if (order.Status != "Pending" || secondsLeft == 0)
            {
                TempData["EventNotice"] = "Sifarişin vaxtı bitib və yerlər azad edilib. Yenidən seçə bilərsiniz.";
                return RedirectToAction(nameof(Details), new { id = order.EventId });
            }

            return View(new EventCheckoutVM { Order = order, SecondsLeft = secondsLeft });
        }

        [Authorize]
        [HttpPost("/Events/Checkout/{orderId:long}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(long orderId, bool success)
        {
            HttpResponseMessage response;
            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                response = await client.PostAsJsonAsync(
                    $"api/events/orders/{orderId}/demo-complete", new { Success = success }, JsonOptions);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogError(ex, "Bilet ödənişini tamamlamaq üçün Api-yə qoşulmaq alınmadı.");
                TempData["EventError"] = ServerUnavailable;
                return RedirectToAction(nameof(Checkout), new { orderId });
            }

            if (!response.IsSuccessStatusCode)
            {
                TempData["EventError"] = await TryReadErrorAsync(response) ?? "Ödəniş tamamlana bilmədi.";
                return RedirectToAction(nameof(Checkout), new { orderId });
            }

            var result = await response.Content.ReadFromJsonAsync<EventOrderCompleteDto>(JsonOptions);
            if (result?.Status == "Paid")
                return RedirectToAction(nameof(Done), new { orderId });

            var order = await GetJsonAsync<EventOrderDto>($"api/events/orders/{orderId}");
            TempData["EventNotice"] = "Ödəniş uğursuz oldu. Yerlər azad edildi, istəsəniz yenidən seçə bilərsiniz.";
            return order != null
                ? RedirectToAction(nameof(Details), new { id = order.EventId })
                : RedirectToAction(nameof(Index));
        }

        [Authorize]
        [HttpGet("/Events/Done/{orderId:long}")]
        public async Task<IActionResult> Done(long orderId)
        {
            var order = await GetJsonAsync<EventOrderDto>($"api/events/orders/{orderId}");
            if (order == null) return RedirectToAction(nameof(Index));
            if (order.Status != "Paid") return RedirectToAction(nameof(Checkout), new { orderId });

            return View(new EventDoneVM { Order = order });
        }

        [Authorize]
        [HttpPost("/Events/Done/{orderId:long}/Resend")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Resend(long orderId, string? returnTo)
        {
            string message;
            var ok = false;

            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                var response = await client.PostAsync($"api/events/orders/{orderId}/resend", null);
                if (response.IsSuccessStatusCode)
                {
                    ok = true;
                    message = "Biletlər e-poçt ünvanınıza yenidən göndərildi.";
                }
                else
                {
                    message = await TryReadErrorAsync(response) ?? "Bilet e-poçtu göndərilə bilmədi.";
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                message = ServerUnavailable;
            }

            TempData[ok ? "Success" : "Error"] = message;
            if (returnTo == "profile")
                return Redirect($"/Profile/Tickets?open={orderId}");
            return RedirectToAction(nameof(Done), new { orderId });
        }


        private async Task<T?> GetJsonAsync<T>(string url) where T : class
        {
            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                var response = await client.GetAsync(url);
                if (response.StatusCode == HttpStatusCode.Unauthorized) return null;
                if (!response.IsSuccessStatusCode) return null;
                return await response.Content.ReadFromJsonAsync<T>(JsonOptions);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or NotSupportedException)
            {
                return null;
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
