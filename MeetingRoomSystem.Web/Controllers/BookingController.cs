using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities;
using MeetingRoomSystem.Web.Utilities.Enums;
using MeetingRoomSystem.Web.ViewModels.Bookings;

namespace MeetingRoomSystem.Web.Controllers
{
    [Authorize]
    public class BookingController : Controller
    {
        private const int MinHourlyMinutes = 30;
        private const int MaxHourlyMinutes = 24 * 60;
        private const int MinMonthlyDays = 28;
        private const int MaxMonthlyDays = 366;

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<BookingController> _logger;

        public BookingController(IHttpClientFactory httpClientFactory, ILogger<BookingController> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Create(BookingFormVM model)
        {
            if (User.IsInRole("Admin"))
                return RedirectToAction("Create", "Bookings", new { area = "Admin" });

            ModelState.Clear();

            var redirect = await LoadRoomAsync(model);
            if (redirect != null) return redirect;

            ApplyDefaults(model);

            if (TryBuild(model, out var start, out var end, out _))
                FillEstimate(model, start, end);

            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken, ActionName("Create")]
        public async Task<IActionResult> CreatePost(BookingFormVM model)
        {
            if (User.IsInRole("Admin"))
                return RedirectToAction("Create", "Bookings", new { area = "Admin" });

            var redirect = await LoadRoomAsync(model);
            if (redirect != null) return redirect;

            var room = model.Room!;

            if (!ModelState.IsValid)
            {
                ModelState.AddModelError(string.Empty, "Tarix və saat sahələrini düzgün doldurun.");
                return View(model);
            }

            if (!TryBuild(model, out var start, out var end, out var error))
            {
                ModelState.AddModelError(string.Empty, error ?? "Vaxt aralığı düzgün deyil.");
                return View(model);
            }

            var note = (model.Note ?? string.Empty).Trim();
            if (note.Length > 500)
            {
                ModelState.AddModelError(string.Empty, "Qeyd 500 simvoldan uzun ola bilməz.");
                FillEstimate(model, start, end);
                return View(model);
            }

            var title = (model.Title ?? string.Empty).Trim();
            if (title.Length > 150)
            {
                ModelState.AddModelError(string.Empty, "Başlıq 150 simvoldan uzun ola bilməz.");
                FillEstimate(model, start, end);
                return View(model);
            }
            if (title.Length == 0)
                title = $"{room.Name} bronu";

            var participants = new List<string>();
            if (model.Kind == BookingType.Hourly)
            {
                participants = ParseParticipants(model.ParticipantsRaw);

                string? participantsError = null;
                if (participants.Count > room.Capacity)
                    participantsError = $"İştirakçıların sayı otağın tutumunu ({room.Capacity}) aşa bilməz.";
                else if (participants.Any(p => p.Length > 150))
                    participantsError = "İştirakçı adı 150 simvoldan uzun ola bilməz.";

                if (participantsError != null)
                {
                    ModelState.AddModelError(string.Empty, participantsError);
                    FillEstimate(model, start, end);
                    return View(model);
                }
            }

            HttpResponseMessage response;
            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                response = await client.PostAsJsonAsync("api/bookings", new
                {
                    RoomId = room.Id,
                    Title = title,
                    StartTime = start,
                    EndTime = end,
                    Type = model.Kind,
                    Participants = participants,
                    Note = string.IsNullOrEmpty(note) ? null : note,
                }, JsonOptions);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogError(ex, "Bron sorğusu üçün Api-yə qoşulmaq alınmadı.");
                ModelState.AddModelError(string.Empty, "Server əlçatan deyil. Bir az sonra yenidən cəhd edin.");
                FillEstimate(model, start, end);
                return View(model);
            }

            if (!response.IsSuccessStatusCode)
            {
                var apiError = await TryReadErrorAsync(response);
                _logger.LogWarning("Bron sorğusu rədd edildi: {Status} {Error}", (int)response.StatusCode, apiError);
                ModelState.AddModelError(string.Empty, apiError ?? "Sorğu göndərilə bilmədi. Bir az sonra yenidən cəhd edin.");
                FillEstimate(model, start, end);
                return View(model);
            }

            var created = await response.Content.ReadFromJsonAsync<BookingDto>(JsonOptions);
            return RedirectToAction(nameof(Sent), new { id = created?.Id ?? 0 });
        }

        [HttpGet]
        public async Task<IActionResult> Sent(long id)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.GetAsync($"api/bookings/{id}");
            if (!response.IsSuccessStatusCode)
                return RedirectToAction("Index", "Rooms");

            var booking = await response.Content.ReadFromJsonAsync<BookingDto>(JsonOptions);
            if (booking == null)
                return RedirectToAction("Index", "Rooms");

            int? capacity = null;
            var roomResponse = await client.GetAsync($"api/public/rooms/{booking.RoomId}");
            if (roomResponse.IsSuccessStatusCode)
                capacity = (await roomResponse.Content.ReadFromJsonAsync<PublicRoomDto>(JsonOptions))?.Capacity;

            var secondsLeft = 0;
            if (booking.Status == BookingStatus.AwaitingPayment && booking.PaymentDueAt.HasValue)
            {
                var due = DateTime.SpecifyKind(booking.PaymentDueAt.Value, DateTimeKind.Utc);
                secondsLeft = (int)Math.Max(0, (due - DateTime.UtcNow).TotalSeconds);
            }

            string? qrToken = null;
            if (BookingDisplay.IsCoworkingSubscription(booking)
                && booking.Status == BookingStatus.Confirmed
                && booking.PaymentStatus == BookingPaymentStatus.Paid)
            {
                var qrResponse = await client.GetAsync($"api/coworking/subscriptions/{id}/qr");
                if (qrResponse.IsSuccessStatusCode)
                    qrToken = (await qrResponse.Content.ReadFromJsonAsync<CoworkingQrDto>(JsonOptions))?.Token;
            }

            return View(new BookingSentVM { Booking = booking, Capacity = capacity, PaymentSecondsLeft = secondsLeft, QrToken = qrToken });
        }

        // ---------- köməkçilər ----------

        private async Task<IActionResult?> LoadRoomAsync(BookingFormVM model)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var response = await client.GetAsync($"api/public/rooms/{model.RoomId}");
            if (response.StatusCode == HttpStatusCode.NotFound)
                return NotFound();
            response.EnsureSuccessStatusCode();

            var room = await response.Content.ReadFromJsonAsync<PublicRoomDto>(JsonOptions);
            if (room == null)
                return NotFound();

            if (room.Type == RoomType.Coworking)
                return Redirect("/Rooms?type=Coworking");

            model.Room = room;
            model.Kind = room.Type == RoomType.Office ? BookingType.Monthly : BookingType.Hourly;

            var priceResponse = await client.GetAsync($"api/rooms/{room.Id}");
            if (priceResponse.IsSuccessStatusCode)
            {
                var priced = await priceResponse.Content.ReadFromJsonAsync<RoomDto>(JsonOptions);
                if (priced != null)
                {
                    model.PricePerHour = priced.PricePerHour;
                    model.PricePerMonth = priced.PricePerMonth;
                    model.PriceKnown = true;
                }
            }

            return null;
        }

        private static List<string> ParseParticipants(string? raw) =>
            System.Text.RegularExpressions.Regex.Replace(raw ?? string.Empty, @"\s+", " ")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

        private static void ApplyDefaults(BookingFormVM m)
        {
            var today = BakuTime.Today;

            if (m.Kind == BookingType.Monthly)
            {
                if (m.Date == null || m.Date.Value.Date <= today) m.Date = today.AddDays(1);
                if (m.EndDate == null || m.EndDate.Value.Date < m.Date.Value.Date) m.EndDate = m.Date.Value.AddMonths(1);
            }
            else
            {
                if (m.Date == null || m.Date.Value.Date < today) m.Date = today;
                if (m.EndDate == null || m.EndDate.Value.Date < m.Date.Value.Date) m.EndDate = m.Date;
            }
        }

        private static bool TryBuild(BookingFormVM m, out DateTime start, out DateTime end, out string? error)
        {
            start = end = default;
            error = null;

            if (m.Date == null)
            {
                error = "Başlama tarixini seçin.";
                return false;
            }

            if (m.Kind == BookingType.Monthly)
            {
                if (m.EndDate == null)
                {
                    error = "Bitmə tarixini seçin.";
                    return false;
                }

                start = m.Date.Value.Date;
                end = m.EndDate.Value.Date.AddDays(1);

                if (start <= BakuTime.Today)
                {
                    error = "Ofis üçün başlama tarixi sabahdan etibarən olmalıdır.";
                    return false;
                }

                var days = (end - start).TotalDays;
                if (days < MinMonthlyDays)
                {
                    error = $"Ofis minimum {MinMonthlyDays} gün üçün icarəyə verilir.";
                    return false;
                }
                if (days > MaxMonthlyDays)
                {
                    error = $"Ofis maksimum {MaxMonthlyDays} gün üçün icarəyə verilə bilər.";
                    return false;
                }

                return true;
            }

            if (m.From == null || m.To == null)
            {
                error = "Başlama və bitmə saatını seçin.";
                return false;
            }

            start = m.Date.Value.Date + m.From.Value;
            end = (m.EndDate ?? m.Date).Value.Date + m.To.Value;

            if (end <= start)
            {
                error = "Bitmə vaxtı başlanğıcdan sonra olmalıdır.";
                return false;
            }

            if (start <= BakuTime.Now)
            {
                error = "Başlama vaxtı keçmişdə ola bilməz.";
                return false;
            }

            var minutes = (end - start).TotalMinutes;
            if (minutes < MinHourlyMinutes)
            {
                error = $"Minimum bron müddəti {MinHourlyMinutes} dəqiqədir.";
                return false;
            }
            if (minutes > MaxHourlyMinutes)
            {
                error = "Saatlıq bron maksimum 24 saat ola bilər.";
                return false;
            }

            return true;
        }

        private static void FillEstimate(BookingFormVM m, DateTime start, DateTime end)
        {
            var span = end - start;

            if (m.Kind == BookingType.Monthly)
            {
                var days = (int)Math.Ceiling(span.TotalDays);
                m.DurationText = $"{days} gün";
                if (m.PriceKnown)
                    m.Estimate = Math.Round(m.PricePerMonth * days / 30m, 2);
            }
            else
            {
                var hours = (decimal)span.TotalHours;
                m.DurationText = span.TotalMinutes % 60 == 0
                    ? $"{(int)span.TotalHours} saat"
                    : $"{(int)span.TotalHours} saat {span.Minutes} dəq";
                if (m.PriceKnown)
                    m.Estimate = Math.Round(m.PricePerHour * hours, 2);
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
