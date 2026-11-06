using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities.Enums;
using MeetingRoomSystem.Web.ViewModels.Payments;

namespace MeetingRoomSystem.Web.Controllers
{
    [Authorize]
    public class PaymentController : Controller
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<PaymentController> _logger;

        public PaymentController(IHttpClientFactory httpClientFactory, ILogger<PaymentController> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Checkout(long id)
        {
            if (User.IsInRole("Admin"))
                return RedirectToAction("Index", "Bookings", new { area = "Admin" });

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var bookingResponse = await client.GetAsync($"api/bookings/{id}");
            if (!bookingResponse.IsSuccessStatusCode)
                return RedirectToAction("Index", "Rooms");

            var booking = await bookingResponse.Content.ReadFromJsonAsync<BookingDto>(JsonOptions);
            if (booking == null)
                return RedirectToAction("Index", "Rooms");

            var topUp = booking.Status == BookingStatus.Confirmed
                && booking.PendingChange?.Status == BookingChangeStatus.AwaitingPayment;

            if (booking.Status != BookingStatus.AwaitingPayment && !topUp)
                return RedirectToAction("Sent", "Booking", new { id });

            HttpResponseMessage startResponse;
            try
            {
                startResponse = await client.PostAsync($"api/payments/start/{id}", null);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogError(ex, "Ödənişi başlatmaq üçün Api-yə qoşulmaq alınmadı.");
                TempData["PayError"] = "Server əlçatan deyil. Bir az sonra yenidən cəhd edin.";
                return RedirectToAction("Sent", "Booking", new { id });
            }

            if (!startResponse.IsSuccessStatusCode)
            {
                TempData["PayError"] = await TryReadErrorAsync(startResponse) ?? "Ödəniş başladıla bilmədi.";
                return RedirectToAction("Sent", "Booking", new { id });
            }

            var payment = await startResponse.Content.ReadFromJsonAsync<PaymentStartDto>(JsonOptions);
            if (payment == null)
                return RedirectToAction("Sent", "Booking", new { id });

            if (!payment.IsDemo && !string.IsNullOrWhiteSpace(payment.RedirectUrl))
                return Redirect(payment.RedirectUrl);

            var due = DateTime.SpecifyKind(payment.DueAt, DateTimeKind.Utc);
            var secondsLeft = (int)Math.Max(0, (due - DateTime.UtcNow).TotalSeconds);

            return View(new PaymentCheckoutVM { Booking = booking, Payment = payment, SecondsLeft = secondsLeft, TopUp = topUp });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(long paymentId, long bookingId, bool success)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            HttpResponseMessage response;
            try
            {
                response = await client.PostAsJsonAsync(
                    $"api/payments/{paymentId}/demo-complete", new { Success = success }, JsonOptions);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogError(ex, "Ödənişi tamamlamaq üçün Api-yə qoşulmaq alınmadı.");
                TempData["PayError"] = "Server əlçatan deyil. Bir az sonra yenidən cəhd edin.";
                return RedirectToAction(nameof(Checkout), new { id = bookingId });
            }

            if (!response.IsSuccessStatusCode)
            {
                TempData["PayError"] = await TryReadErrorAsync(response) ?? "Ödəniş tamamlana bilmədi.";
                return RedirectToAction(nameof(Checkout), new { id = bookingId });
            }

            var result = await response.Content.ReadFromJsonAsync<PaymentCompleteDto>(JsonOptions);
            if (result?.Status == "Paid")
                return RedirectToAction("Sent", "Booking", new { id = bookingId });

            TempData["PayError"] = "Ödəniş uğursuz oldu və ya ləğv edildi. Sorğu bağlandı, ödəniş linki deaktiv edildi. Lazım olsa yeni sorğu göndərə bilərsiniz.";
            return RedirectToAction("Sent", "Booking", new { id = bookingId });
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
