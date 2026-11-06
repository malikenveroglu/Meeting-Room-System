using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities.Enums;
using MeetingRoomSystem.Web.Utilities.Extensions;
using MeetingRoomSystem.Web.ViewModels.Admin.Bookings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MeetingRoomSystem.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class BookingsController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private const int PageSize = 10;

        public BookingsController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            BookingStatus? status,
            DateTime? dateFrom,
            DateTime? dateTo,
            long? roomId,
            string? organiserId,
            string? search,
            int page = 1,
            int upcomingPage = 1,
            int cancelledPage = 1,
            int rejectedPage = 1)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var common = string.Empty;
            if (roomId is > 0) common += $"&roomId={roomId}";
            if (!string.IsNullOrWhiteSpace(organiserId)) common += $"&organiserId={Uri.EscapeDataString(organiserId)}";
            if (!string.IsNullOrWhiteSpace(search)) common += $"&search={Uri.EscapeDataString(search)}";

            var dateFromParam = dateFrom.HasValue
                ? $"&dateFrom={Uri.EscapeDataString(dateFrom.Value.ToString("o"))}" : string.Empty;
            var dateToParam = dateTo.HasValue
                ? $"&dateTo={Uri.EscapeDataString(dateTo.Value.ToEndOfDayParam())}" : string.Empty;
            var dates = dateFromParam + dateToParam;

            var url = $"api/bookings?page={page}&pageSize={PageSize}{dates}{common}";
            if (status.HasValue) url += $"&status={status.Value}";

            var result = new PagedResultDto<BookingDto>(new List<BookingDto>(), page, PageSize, 0);

            var response = await client.GetAsync(url);
            if (response.IsSuccessStatusCode)
            {
                result = await response.Content.ReadFromJsonAsync<PagedResultDto<BookingDto>>(JsonOptions) ?? result;
            }
            else
            {
                TempData["Error"] = "Bronlar yüklənərkən xəta baş verdi.";
            }

            var rooms = await LoadFilterRoomsAsync(client);

            var usersResponse = await client.GetAsync("api/accounts?pageSize=1000");
            var organisers = usersResponse.IsSuccessStatusCode
                ? (await usersResponse.Content.ReadFromJsonAsync<PagedResultDto<UserDto>>(JsonOptions))?.Items ?? new()
                : new List<UserDto>();

            var bakuZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku");
            var nowBaku = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, bakuZone);
            var todayBaku = nowBaku.Date;
            var tomorrowBaku = todayBaku.AddDays(1);

            var todayResponse = await client.GetAsync($"api/bookings/day?date={todayBaku:yyyy-MM-dd}");
            List<BookingDto> todayBookings = todayResponse.IsSuccessStatusCode
                ? await todayResponse.Content.ReadFromJsonAsync<List<BookingDto>>(JsonOptions) ?? new()
                : new();
            todayBookings = todayBookings.Where(b => b.Status is not (BookingStatus.Rejected or BookingStatus.PaymentExpired)).ToList();
            if (roomId is > 0)
                todayBookings = todayBookings.Where(b => b.RoomId == roomId).ToList();
            if (!string.IsNullOrWhiteSpace(organiserId))
                todayBookings = todayBookings.Where(b => b.OrganiserId == organiserId).ToList();
            if (!string.IsNullOrWhiteSpace(search))
                todayBookings = todayBookings
                    .Where(b => b.Title.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();

            var upcomingFrom = dateFrom.HasValue && dateFrom.Value.Date > tomorrowBaku
                ? dateFrom.Value.Date : tomorrowBaku;
            var upcomingResult = new PagedResultDto<BookingDto>(new List<BookingDto>(), upcomingPage, 10, 0);
            var upcomingResponse = await client.GetAsync(
                $"api/bookings?status=Confirmed&dateFrom={upcomingFrom:yyyy-MM-dd}{dateToParam}{common}" +
                $"&sortAscending=true&page={upcomingPage}&pageSize=10");
            if (upcomingResponse.IsSuccessStatusCode)
            {
                upcomingResult = await upcomingResponse.Content.ReadFromJsonAsync<PagedResultDto<BookingDto>>(JsonOptions) ?? upcomingResult;
            }

            var cancelledResult = new PagedResultDto<BookingDto>(new List<BookingDto>(), cancelledPage, 10, 0);
            var cancelledResponse = await client.GetAsync(
                $"api/bookings?status=Cancelled&page={cancelledPage}&pageSize=10{dates}{common}");
            if (cancelledResponse.IsSuccessStatusCode)
            {
                cancelledResult = await cancelledResponse.Content.ReadFromJsonAsync<PagedResultDto<BookingDto>>(JsonOptions) ?? cancelledResult;
            }

            var pendingResult = new PagedResultDto<BookingDto>(new List<BookingDto>(), 1, 20, 0);
            var pendingResponse = await client.GetAsync(
                $"api/bookings?status=Pending&sortAscending=true&page=1&pageSize=20{dates}{common}");
            if (pendingResponse.IsSuccessStatusCode)
            {
                pendingResult = await pendingResponse.Content.ReadFromJsonAsync<PagedResultDto<BookingDto>>(JsonOptions) ?? pendingResult;
            }

            var changeResult = new PagedResultDto<BookingDto>(new List<BookingDto>(), 1, 20, 0);
            var changeResponse = await client.GetAsync(
                "api/bookings?hasChangeRequest=true&sortAscending=true&page=1&pageSize=20");
            if (changeResponse.IsSuccessStatusCode)
            {
                changeResult = await changeResponse.Content.ReadFromJsonAsync<PagedResultDto<BookingDto>>(JsonOptions) ?? changeResult;
            }

            var rejectedResult = new PagedResultDto<BookingDto>(new List<BookingDto>(), rejectedPage, 10, 0);
            var rejectedResponse = await client.GetAsync(
                $"api/bookings?status=Rejected&page={rejectedPage}&pageSize=10{dates}{common}");
            if (rejectedResponse.IsSuccessStatusCode)
            {
                rejectedResult = await rejectedResponse.Content.ReadFromJsonAsync<PagedResultDto<BookingDto>>(JsonOptions) ?? rejectedResult;
            }

            ViewData["Status"] = status;
            ViewData["DateFrom"] = dateFrom;
            ViewData["DateTo"] = dateTo;
            ViewData["RoomId"] = roomId;
            ViewData["OrganiserId"] = organiserId;
            ViewData["Search"] = search;
            ViewData["Rooms"] = rooms;
            ViewData["Organisers"] = organisers;
            ViewData["TodayBookings"] = todayBookings;
            ViewData["UpcomingBookings"] = upcomingResult;
            ViewData["CancelledBookings"] = cancelledResult;
            ViewData["PendingBookings"] = pendingResult;
            ViewData["RejectedBookings"] = rejectedResult;
            ViewData["ChangeRequests"] = changeResult;

            return View(result);
        }

        [HttpGet]
        public async Task<IActionResult> AllBookings(
            BookingStatus? status,
            DateTime? dateFrom,
            DateTime? dateTo,
            long? roomId,
            string? organiserId,
            string? search,
            int page = 1)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var url = $"api/bookings?page={page}&pageSize={PageSize}";
            if (status.HasValue) url += $"&status={status.Value}";
            if (dateFrom.HasValue) url += $"&dateFrom={Uri.EscapeDataString(dateFrom.Value.ToString("o"))}";
            if (dateTo.HasValue) url += $"&dateTo={Uri.EscapeDataString(dateTo.Value.ToEndOfDayParam())}";
            if (roomId is > 0) url += $"&roomId={roomId}";
            if (!string.IsNullOrWhiteSpace(organiserId)) url += $"&organiserId={Uri.EscapeDataString(organiserId)}";
            if (!string.IsNullOrWhiteSpace(search)) url += $"&search={Uri.EscapeDataString(search)}";

            var result = new PagedResultDto<BookingDto>(new List<BookingDto>(), page, PageSize, 0);

            var response = await client.GetAsync(url);
            if (response.IsSuccessStatusCode)
            {
                result = await response.Content.ReadFromJsonAsync<PagedResultDto<BookingDto>>(JsonOptions) ?? result;
            }
            else
            {
                TempData["Error"] = "Bronlar yüklənərkən xəta baş verdi.";
            }

            var rooms = await LoadFilterRoomsAsync(client);

            var usersResponse = await client.GetAsync("api/accounts?pageSize=1000");
            var organisers = usersResponse.IsSuccessStatusCode
                ? (await usersResponse.Content.ReadFromJsonAsync<PagedResultDto<UserDto>>(JsonOptions))?.Items ?? new()
                : new List<UserDto>();

            ViewData["Status"] = status;
            ViewData["DateFrom"] = dateFrom;
            ViewData["DateTo"] = dateTo;
            ViewData["RoomId"] = roomId;
            ViewData["OrganiserId"] = organiserId;
            ViewData["Search"] = search;
            ViewData["Rooms"] = rooms;
            ViewData["Organisers"] = organisers;

            return View(result);
        }

        [HttpGet]
        public async Task<IActionResult> UpcomingBookings(
            DateTime? dateFrom,
            DateTime? dateTo,
            long? roomId,
            string? organiserId,
            string? search,
            int page = 1)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var bakuZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku");
            var nowBaku = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, bakuZone);
            var tomorrowBaku = nowBaku.Date.AddDays(1);

            var effectiveFrom = dateFrom.HasValue && dateFrom.Value.Date > tomorrowBaku ? dateFrom.Value.Date : tomorrowBaku;

            var url = $"api/bookings?status=Confirmed&dateFrom={effectiveFrom:yyyy-MM-dd}&sortAscending=true&page={page}&pageSize={PageSize}";
            if (dateTo.HasValue) url += $"&dateTo={Uri.EscapeDataString(dateTo.Value.ToEndOfDayParam())}";
            if (roomId is > 0) url += $"&roomId={roomId}";
            if (!string.IsNullOrWhiteSpace(organiserId)) url += $"&organiserId={Uri.EscapeDataString(organiserId)}";
            if (!string.IsNullOrWhiteSpace(search)) url += $"&search={Uri.EscapeDataString(search)}";

            var result = new PagedResultDto<BookingDto>(new List<BookingDto>(), page, PageSize, 0);
            var response = await client.GetAsync(url);
            if (response.IsSuccessStatusCode)
            {
                result = await response.Content.ReadFromJsonAsync<PagedResultDto<BookingDto>>(JsonOptions) ?? result;
            }
            else
            {
                TempData["Error"] = "Gələcək bronlar yüklənərkən xəta baş verdi.";
            }

            var rooms = await LoadFilterRoomsAsync(client);

            var usersResponse = await client.GetAsync("api/accounts?pageSize=1000");
            var organisers = usersResponse.IsSuccessStatusCode
                ? (await usersResponse.Content.ReadFromJsonAsync<PagedResultDto<UserDto>>(JsonOptions))?.Items ?? new()
                : new List<UserDto>();

            ViewData["DateFrom"] = dateFrom;
            ViewData["DateTo"] = dateTo;
            ViewData["RoomId"] = roomId;
            ViewData["OrganiserId"] = organiserId;
            ViewData["Search"] = search;
            ViewData["Rooms"] = rooms;
            ViewData["Organisers"] = organisers;

            return View(result);
        }

        [HttpGet]
        public async Task<IActionResult> CancelledBookings(
            DateTime? dateFrom,
            DateTime? dateTo,
            long? roomId,
            string? organiserId,
            string? search,
            int page = 1)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var url = $"api/bookings?status=Cancelled&page={page}&pageSize={PageSize}";
            if (dateFrom.HasValue) url += $"&dateFrom={Uri.EscapeDataString(dateFrom.Value.ToString("o"))}";
            if (dateTo.HasValue) url += $"&dateTo={Uri.EscapeDataString(dateTo.Value.ToEndOfDayParam())}";
            if (roomId is > 0) url += $"&roomId={roomId}";
            if (!string.IsNullOrWhiteSpace(organiserId)) url += $"&organiserId={Uri.EscapeDataString(organiserId)}";
            if (!string.IsNullOrWhiteSpace(search)) url += $"&search={Uri.EscapeDataString(search)}";

            var result = new PagedResultDto<BookingDto>(new List<BookingDto>(), page, PageSize, 0);
            var response = await client.GetAsync(url);
            if (response.IsSuccessStatusCode)
            {
                result = await response.Content.ReadFromJsonAsync<PagedResultDto<BookingDto>>(JsonOptions) ?? result;
            }
            else
            {
                TempData["Error"] = "Ləğv edilmiş bronlar yüklənərkən xəta baş verdi.";
            }

            var rooms = await LoadFilterRoomsAsync(client);

            var usersResponse = await client.GetAsync("api/accounts?pageSize=1000");
            var organisers = usersResponse.IsSuccessStatusCode
                ? (await usersResponse.Content.ReadFromJsonAsync<PagedResultDto<UserDto>>(JsonOptions))?.Items ?? new()
                : new List<UserDto>();

            ViewData["DateFrom"] = dateFrom;
            ViewData["DateTo"] = dateTo;
            ViewData["RoomId"] = roomId;
            ViewData["OrganiserId"] = organiserId;
            ViewData["Search"] = search;
            ViewData["Rooms"] = rooms;
            ViewData["Organisers"] = organisers;

            return View(result);
        }

        [HttpPost]
        public async Task<IActionResult> Cancel(long id, string? reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "Ləğv səbəbi tələb olunur.";
                return RedirectToAction(nameof(Index));
            }

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.DeleteAsync($"api/bookings/{id}?reason={Uri.EscapeDataString(reason.Trim())}");

            if (!response.IsSuccessStatusCode)
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Bron ləğv edilərkən xəta baş verdi.";
            else
                TempData["Success"] = "Bron ləğv edildi.";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(long id)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var response = await client.GetAsync($"api/bookings/{id}");
            if (!response.IsSuccessStatusCode)
                return NotFound();

            var booking = await response.Content.ReadFromJsonAsync<BookingDto>(JsonOptions);
            if (booking is null)
                return NotFound();

            RoomDto? room = null;
            var roomResponse = await client.GetAsync($"api/rooms/{booking.RoomId}");
            if (roomResponse.IsSuccessStatusCode)
                room = await roomResponse.Content.ReadFromJsonAsync<RoomDto>(JsonOptions);

            UserDto? organiser = null;
            var userResponse = await client.GetAsync($"api/accounts/{Uri.EscapeDataString(booking.OrganiserId)}");
            if (userResponse.IsSuccessStatusCode)
                organiser = await userResponse.Content.ReadFromJsonAsync<UserDto>(JsonOptions);

            var history = new List<BookingHistoryDto>();
            var historyResponse = await client.GetAsync($"api/bookings/{id}/history");
            if (historyResponse.IsSuccessStatusCode)
                history = await historyResponse.Content.ReadFromJsonAsync<List<BookingHistoryDto>>(JsonOptions) ?? new();

            return PartialView("_BookingDetails", new BookingDetailsVM
            {
                Booking = booking,
                Room = room,
                Organiser = organiser,
                Company = organiser?.Company,
                History = history
            });
        }

        [HttpPost]
        public async Task<IActionResult> Approve(long id)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.PostAsync($"api/bookings/{id}/approve", null);

            if (!response.IsSuccessStatusCode)
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Sorğu təsdiqlənərkən xəta baş verdi.";
            else
                TempData["Success"] = "Sorğu təsdiqləndi. Otaq 15 dəqiqəlik saxlanıldı, ödəniş linki müştəriyə göndərildi (pulsuz bronlar dərhal təsdiqlənir).";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ApproveChange(long id)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.PostAsync($"api/bookings/{id}/change-request/approve", null);

            if (!response.IsSuccessStatusCode)
            {
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Dəyişiklik təsdiqlənərkən xəta baş verdi.";
                return RedirectToAction(nameof(Index));
            }

            var updated = await response.Content.ReadFromJsonAsync<BookingDto>(JsonOptions);
            TempData["Success"] = updated?.PendingChange?.Status == BookingChangeStatus.AwaitingPayment
                ? "Dəyişiklik təsdiqləndi. Müştəri fərqi ödədikdən sonra yeni vaxt/otaq qüvvəyə minəcək."
                : "Dəyişiklik təsdiqləndi və tətbiq olundu. Qiymət azalıbsa, fərq müştəriyə qaytarıldı.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> RejectChange(long id, string? reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "Rədd səbəbi tələb olunur.";
                return RedirectToAction(nameof(Index));
            }

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.PostAsJsonAsync($"api/bookings/{id}/change-request/reject", new { Reason = reason.Trim() }, JsonOptions);

            if (!response.IsSuccessStatusCode)
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Dəyişiklik rədd edilərkən xəta baş verdi.";
            else
                TempData["Success"] = "Dəyişiklik sorğusu rədd edildi. Bron köhnə halında qalır.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Reject(long id, string? reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "Rədd səbəbi tələb olunur.";
                return RedirectToAction(nameof(Index));
            }

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.PostAsJsonAsync($"api/bookings/{id}/reject", new { Reason = reason }, JsonOptions);

            if (!response.IsSuccessStatusCode)
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Sorğu rədd edilərkən xəta baş verdi.";
            else
                TempData["Success"] = "Sorğu rədd edildi.";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(long id)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.GetAsync($"api/bookings/{id}");

            if (!response.IsSuccessStatusCode)
            {
                TempData["Error"] = "Bron tapılmadı.";
                return RedirectToAction(nameof(Index));
            }

            var booking = await response.Content.ReadFromJsonAsync<BookingDto>(JsonOptions);
            if (booking is null)
            {
                TempData["Error"] = "Bron tapılmadı.";
                return RedirectToAction(nameof(Index));
            }

            if (booking.Status is BookingStatus.Cancelled or BookingStatus.Rejected or BookingStatus.PaymentExpired)
            {
                TempData["Error"] = "Ləğv edilmiş və ya rədd edilmiş bron redaktə edilə bilməz.";
                return RedirectToAction(nameof(Index));
            }

            var bakuNow = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku"));

            if (booking.EndTime < bakuNow)
            {
                TempData["Error"] = "Bitmiş bron dəyişdirilə bilməz.";
                return RedirectToAction(nameof(Index));
            }

            return View(new BookingEditVM
            {
                Id = booking.Id,
                RoomName = booking.RoomName,
                RoomId = booking.RoomId,
                CurrentPrice = booking.TotalPrice,
                OrganiserName = booking.OrganiserName,
                Title = booking.Title,
                StartTime = booking.StartTime,
                EndTime = booking.EndTime,
                Type = booking.Type,
                ParticipantsRaw = string.Join(", ", booking.Participants ?? new List<string>())
            });
        }

        [HttpPost]
        public async Task<IActionResult> Edit(long id, BookingEditVM model)
        {
            if (!ModelState.IsValid) return View(model);

            if (model.EndTime <= model.StartTime)
            {
                ModelState.AddModelError(nameof(model.EndTime), "Bitmə vaxtı başlanğıcdan sonra olmalıdır.");
                return View(model);
            }

            var participants = (model.ParticipantsRaw ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.PutAsJsonAsync($"api/bookings/{id}", new
            {
                Title = model.Title,
                StartTime = model.StartTime,
                EndTime = model.EndTime,
                Type = model.Type,
                Participants = participants,
                RoomId = model.RoomId > 0 ? model.RoomId : (long?)null
            }, JsonOptions);

            if (!response.IsSuccessStatusCode)
            {
                await AddApiErrorAsync(response);
                return View(model);
            }

            TempData["Success"] = "Bron uğurla yeniləndi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> EditOptions(
            long id, DateTime startTime, DateTime endTime, BookingType type, int? participantCount)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var url = $"api/bookings/{id}/edit-options" +
                      $"?startTime={Uri.EscapeDataString(startTime.ToString("o"))}" +
                      $"&endTime={Uri.EscapeDataString(endTime.ToString("o"))}" +
                      $"&type={type}";
            if (participantCount is > 0) url += $"&participantCount={participantCount}";

            HttpResponseMessage response;
            try
            {
                response = await client.GetAsync(url);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                return StatusCode(503, new { error = "Server əlçatan deyil. Bir az sonra yenidən cəhd edin." });
            }

            var body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                var error = await TryReadErrorAsync(response) ?? "Uyğun otaqlar yüklənmədi.";
                return StatusCode((int)response.StatusCode, new { error });
            }

            return Content(body, "application/json");
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var vm = new BookingCreateVM();
            await LoadCreateOptionsAsync(vm);
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Create(BookingCreateVM model, string action)
        {
            foreach (var key in new[]
            {
                nameof(model.OrganiserId), nameof(model.RoomId),
                nameof(model.Title), nameof(model.ParticipantsRaw)
            })
            {
                ModelState.Remove(key);
            }

            await LoadCreateOptionsAsync(model);

            var timesValid =
                ModelState.GetFieldValidationState(nameof(model.StartTime)) != ModelValidationState.Invalid &&
                ModelState.GetFieldValidationState(nameof(model.EndTime)) != ModelValidationState.Invalid;

            if (timesValid && model.EndTime <= model.StartTime)
                ModelState.AddModelError(nameof(model.EndTime), "Bitmə vaxtı başlanğıcdan sonra olmalıdır.");

            if (action == "search")
            {
                if (!ModelState.IsValid) return View(model);

                model.AvailableRooms = await SearchAvailableRoomsAsync(model);
                model.SearchPerformed = true;
                return View(model);
            }

            if (string.IsNullOrWhiteSpace(model.OrganiserId))
                ModelState.AddModelError(nameof(model.OrganiserId), "Təşkilatçı seçilməlidir.");
            if (model.RoomId is null or <= 0)
                ModelState.AddModelError(nameof(model.RoomId), "Otaq seçilməlidir.");
            if (string.IsNullOrWhiteSpace(model.Title))
                ModelState.AddModelError(nameof(model.Title), "Başlıq tələb olunur.");

            if (!ModelState.IsValid)
            {
                model.AvailableRooms = await SearchAvailableRoomsAsync(model);
                model.SearchPerformed = true;
                return View(model);
            }

            var participants = (model.ParticipantsRaw ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            HttpResponseMessage bookResponse;
            try
            {
                bookResponse = await client.PostAsJsonAsync("api/bookings", new
                {
                    RoomId = model.RoomId,
                    Title = model.Title,
                    StartTime = model.StartTime,
                    EndTime = model.EndTime,
                    Type = model.Type,
                    Participants = participants,
                    OrganiserId = model.OrganiserId
                }, JsonOptions);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                ModelState.AddModelError(string.Empty, "Server əlçatan deyil. Bir az sonra yenidən cəhd edin.");
                model.AvailableRooms = await SearchAvailableRoomsAsync(model);
                model.SearchPerformed = true;
                return View(model);
            }

            if (!bookResponse.IsSuccessStatusCode)
            {
                await AddApiErrorAsync(bookResponse);
                model.AvailableRooms = await SearchAvailableRoomsAsync(model);
                model.SearchPerformed = true;
                return View(model);
            }

            TempData["Success"] = "Bron uğurla yaradıldı.";
            return RedirectToAction(nameof(Index));
        }

        // Filtr siyahısı: "api/rooms" coworking otağını qaytarmır, amma abunəliklər bron cədvəllərində həmin otaq üzrə görünür.
        private static async Task<List<RoomDto>> LoadFilterRoomsAsync(HttpClient client)
        {
            var rooms = new List<RoomDto>();

            var roomsResponse = await client.GetAsync("api/rooms?pageSize=1000");
            if (roomsResponse.IsSuccessStatusCode)
                rooms = (await roomsResponse.Content.ReadFromJsonAsync<PagedResultDto<RoomDto>>(JsonOptions))?.Items ?? new List<RoomDto>();

            var coworkingResponse = await client.GetAsync("api/rooms?type=Coworking&pageSize=10");
            if (coworkingResponse.IsSuccessStatusCode)
            {
                var coworking = (await coworkingResponse.Content.ReadFromJsonAsync<PagedResultDto<RoomDto>>(JsonOptions))?.Items ?? new List<RoomDto>();
                rooms.AddRange(coworking.Where(c => rooms.All(r => r.Id != c.Id)));
            }

            return rooms;
        }

        private async Task<List<RoomDto>> SearchAvailableRoomsAsync(BookingCreateVM model)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var url = $"api/bookings/available?startTime={Uri.EscapeDataString(model.StartTime.ToString("o"))}&endTime={Uri.EscapeDataString(model.EndTime.ToString("o"))}";
            if (model.MinCapacity is > 0) url += $"&minCapacity={model.MinCapacity}";
            if (model.FloorId is > 0) url += $"&floorId={model.FloorId}";
            foreach (var eqId in model.SelectedEquipmentIds)
                url += $"&equipmentIds={eqId}";

            var response = await client.GetAsync(url);
            if (!response.IsSuccessStatusCode)
                return new List<RoomDto>();

            var rooms = await response.Content.ReadFromJsonAsync<List<RoomDto>>(JsonOptions) ?? new();
            return rooms.Where(r => r.Type.AllowsBooking(model.Type)).ToList();
        }

        private async Task LoadCreateOptionsAsync(BookingCreateVM vm)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var usersResponse = await client.GetAsync("api/accounts?pageSize=1000");
            var users = usersResponse.IsSuccessStatusCode
                ? (await usersResponse.Content.ReadFromJsonAsync<PagedResultDto<UserDto>>(JsonOptions))?.Items ?? new()
                : new List<UserDto>();
            vm.AvailableOrganisers = users.Where(u => !u.IsBlocked).ToList();

            var floorsResponse = await client.GetAsync("api/floors?pageSize=1000");
            vm.AvailableFloors = floorsResponse.IsSuccessStatusCode
                ? (await floorsResponse.Content.ReadFromJsonAsync<PagedResultDto<FloorDto>>(JsonOptions))?.Items ?? new()
                : new List<FloorDto>();

            var equipmentResponse = await client.GetAsync("api/equipment?pageSize=1000");
            vm.AvailableEquipment = equipmentResponse.IsSuccessStatusCode
                ? (await equipmentResponse.Content.ReadFromJsonAsync<PagedResultDto<EquipmentDto>>(JsonOptions))?.Items ?? new()
                : new List<EquipmentDto>();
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