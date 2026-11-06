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
using MeetingRoomSystem.Web.Utilities.RateLimiting;
using MeetingRoomSystem.Web.ViewModels.Rooms;

namespace MeetingRoomSystem.Web.Controllers
{
    public class RoomsController : Controller
    {
        private const int MinHourlyMinutes = 30;
        private const int MaxHourlyMinutes = 24 * 60;

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly IHttpClientFactory _httpClientFactory;

        public RoomsController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        [RateLimit("RoomSearch")]
        public async Task<IActionResult> Index(RoomsIndexVM model)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var isAuth = User.Identity?.IsAuthenticated == true;
            model.IsAuthenticated = isAuth;

            if (!isAuth)
            {
                model.Date = null;
                model.EndDate = null;
                model.From = null;
                model.To = null;
                model.MinCapacity = null;
                model.FloorId = null;
                model.EquipmentIds = new List<long>();
            }

            var prices = isAuth ? await GetPricesAsync(client) : new Dictionary<long, RoomDto>();

            if (model.Type == RoomType.Coworking)
            {
                model.CoworkingOnly = true;
                await LoadCoworkingAsync(client, model, prices);
                return View(model);
            }

            model.Floors = isAuth ? await GetFloorsAsync(client) : new List<PublicFloorDto>();
            model.Equipment = isAuth ? await GetEquipmentAsync(client) : new List<EquipmentDto>();
            model.EquipmentIds = model.EquipmentIds?.Where(i => i > 0).Distinct().ToList() ?? new List<long>();

            DateTime? start = null, end = null;
            if (model.Date.HasValue || model.EndDate.HasValue || model.From.HasValue || model.To.HasValue)
            {
                if (!(model.Date.HasValue && model.From.HasValue && model.To.HasValue))
                {
                    model.SearchError = "Boş otaqları görmək üçün başlama tarixi, başlama və bitmə saatını tam seç.";
                }
                else if (model.EndDate.HasValue && model.EndDate.Value.Date < model.Date.Value.Date)
                {
                    model.SearchError = "Bitmə tarixi başlama tarixindən əvvəl ola bilməz.";
                }
                else if (model.From.Value < TimeSpan.Zero || model.From.Value >= TimeSpan.FromHours(24)
                      || model.To.Value < TimeSpan.Zero || model.To.Value > TimeSpan.FromHours(24))
                {
                    model.SearchError = "Saat düzgün daxil edilməyib.";
                }
                else
                {
                    start = model.Date.Value.Date + model.From.Value;
                    end = (model.EndDate?.Date ?? model.Date.Value.Date) + model.To.Value;
                    var minutes = (end.Value - start.Value).TotalMinutes;

                    if (end <= start)
                        model.SearchError = "Bitmə vaxtı başlama vaxtından sonra olmalıdır.";
                    else if (minutes < MinHourlyMinutes)
                        model.SearchError = $"Saatlıq bron minimum {MinHourlyMinutes} dəqiqə olmalıdır.";
                    else if (minutes > MaxHourlyMinutes)
                        model.SearchError = "Saatlıq bron maksimum 24 saat ola bilər.";
                    else if (start <= BakuTime.Now)
                        model.SearchError = "Başlama vaxtı keçmişdə ola bilməz.";
                }
            }

            model.SearchActive = model.SearchError == null && start.HasValue && end.HasValue;

            var rooms = new List<PublicRoomDto>();

            if (model.SearchActive && model.Type == RoomType.Office)
            {
                model.SearchNote = "Ofislər aylıq icarəyə verilir, ona görə saat üzrə axtarışda görünmür.";
            }
            else if (model.SearchActive)
            {
                var url = "api/public/rooms/available"
                    + $"?startTime={Uri.EscapeDataString(start!.Value.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture))}"
                    + $"&endTime={Uri.EscapeDataString(end!.Value.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture))}";
                if (model.MinCapacity is > 0) url += $"&minCapacity={model.MinCapacity}";
                if (model.FloorId is > 0) url += $"&floorId={model.FloorId}";
                if (model.Type.HasValue) url += $"&roomType={model.Type.Value}";
                foreach (var eqId in model.EquipmentIds) url += $"&equipmentIds={eqId}";

                var response = await client.GetAsync(url);
                if (response.IsSuccessStatusCode)
                {
                    rooms = await response.Content.ReadFromJsonAsync<List<PublicRoomDto>>(JsonOptions) ?? new();
                }
                else
                {
                    model.SearchActive = false;
                    model.SearchError = await ReadErrorAsync(response) ?? "Otaqlar yüklənərkən xəta baş verdi.";
                }
            }

            if (!model.SearchActive)
            {
                var url = "api/public/rooms?pageSize=50";
                if (model.Type.HasValue) url += $"&type={model.Type.Value}";
                if (model.MinCapacity is > 0) url += $"&minCapacity={model.MinCapacity}";
                if (model.FloorId is > 0) url += $"&floorId={model.FloorId}";
                foreach (var eqId in model.EquipmentIds) url += $"&equipmentIds={eqId}";

                var response = await client.GetAsync(url);
                if (response.IsSuccessStatusCode)
                {
                    var paged = await response.Content.ReadFromJsonAsync<PagedResultDto<PublicRoomDto>>(JsonOptions);
                    rooms = paged?.Items ?? new();
                }
                else
                {
                    model.SearchError ??= "Otaqlar yüklənərkən xəta baş verdi.";
                }
            }

            var dateText = model.SearchActive ? model.Date!.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null;
            var fromText = model.SearchActive ? model.From!.Value.ToString(@"hh\:mm", CultureInfo.InvariantCulture) : null;
            var toText = model.SearchActive ? model.To!.Value.ToString(@"hh\:mm", CultureInfo.InvariantCulture) : null;
            var endDateText = model.SearchActive && end!.Value.Date != start!.Value.Date
                ? end.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : null;

            var ratings = await GetRatingsAsync(client, rooms.Select(r => r.Id).ToList());

            model.Rooms = rooms
                .Select(r =>
                {
                    prices.TryGetValue(r.Id, out var price);
                    ratings.TryGetValue(r.Id, out var rating);
                    return new RoomCardVM(r, price, dateText, fromText, toText, rating, endDateText);
                })
                .ToList();

            await LoadCoworkingAsync(client, model, prices);

            return View(model);
        }

        private static async Task LoadCoworkingAsync(HttpClient client, RoomsIndexVM model, Dictionary<long, RoomDto> prices)
        {
            var cwResponse = await client.GetAsync("api/public/rooms?type=Coworking&pageSize=1");
            if (!cwResponse.IsSuccessStatusCode)
                return;

            var cwPaged = await cwResponse.Content.ReadFromJsonAsync<PagedResultDto<PublicRoomDto>>(JsonOptions);
            model.Coworking = cwPaged?.Items.FirstOrDefault();
            if (model.Coworking != null && prices.TryGetValue(model.Coworking.Id, out var cwPrice))
                model.CoworkingPrice = cwPrice;
        }

        [HttpGet]
        public async Task<IActionResult> CalendarBusy(long id, DateTime start, DateTime end)
        {
            if (User.Identity?.IsAuthenticated != true)
                return StatusCode(401, new { error = "Təqvimə baxmaq üçün daxil olun." });

            var from = start.Date;
            var days = Math.Clamp((int)Math.Ceiling((end - from).TotalDays), 1, 62);

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            HttpResponseMessage response;
            try
            {
                response = await client.GetAsync(
                    $"api/public/rooms/{id}/busy?date={from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}&days={days}");
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                return StatusCode(503, new { error = "Server hazırda əlçatan deyil." });
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
                return NotFound(new { error = "Otaq tapılmadı." });

            if (!response.IsSuccessStatusCode)
                return StatusCode((int)response.StatusCode, new { error = "Təqvim yüklənmədi." });

            var availability = await response.Content.ReadFromJsonAsync<RoomAvailabilityDto>(JsonOptions);

            var slots = (availability?.BusySlots ?? new List<BusySlotDto>())
                .Select(s => new { start = s.Start, end = s.End })
                .ToList();

            return Json(slots);
        }

        [HttpGet]
        public async Task<IActionResult> Details(
            long id,
            DateTime? date,
            DateTime? endDate,
            [FromQuery(Name = "from")] TimeSpan? fromTime,
            [FromQuery(Name = "to")] TimeSpan? toTime,
            string? month = null,
            int reviewPage = 1)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var response = await client.GetAsync($"api/public/rooms/{id}");
            if (response.StatusCode == HttpStatusCode.NotFound)
                return NotFound();
            response.EnsureSuccessStatusCode();

            var room = await response.Content.ReadFromJsonAsync<PublicRoomDto>(JsonOptions);
            if (room == null)
                return NotFound();

            if (room.Type == RoomType.Coworking)
                return Redirect("/Rooms?type=Coworking");

            var isAuth = User.Identity?.IsAuthenticated == true;
            var day = (date?.Date ?? BakuTime.Today);
            var endDay = endDate?.Date ?? day;
            if (endDay < day) endDay = day;

            var vm = new RoomDetailsVM
            {
                Room = room,
                IsAuthenticated = isAuth,
                IsHourly = room.Type is RoomType.ConferenceHall or RoomType.MeetingRoom,
                Date = day,
                EndDate = endDay > day ? endDay : null,
                From = fromTime,
                To = toTime,
            };

            if (isAuth)
            {
                var priceResponse = await client.GetAsync($"api/rooms/{id}");
                if (priceResponse.IsSuccessStatusCode)
                {
                    var priced = await priceResponse.Content.ReadFromJsonAsync<RoomDto>(JsonOptions);
                    vm.PricePerHour = priced?.PricePerHour;
                    vm.PricePerMonth = priced?.PricePerMonth;
                }
            }

            if (vm.IsHourly && isAuth)
            {
                var busyResponse = await client.GetAsync(
                    $"api/public/rooms/{id}/busy?date={day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");
                if (busyResponse.IsSuccessStatusCode)
                {
                    var availability = await busyResponse.Content.ReadFromJsonAsync<RoomAvailabilityDto>(JsonOptions);
                    vm.Busy = BuildBlocks(availability?.BusySlots ?? new List<BusySlotDto>(), day);
                }

                if (fromTime.HasValue && toTime.HasValue
                    && fromTime.Value >= TimeSpan.Zero && toTime.Value <= TimeSpan.FromHours(24))
                {
                    var selStart = day + fromTime.Value;
                    var selEnd = endDay + toTime.Value;

                    if (selEnd > selStart)
                    {
                        var clipEnd = selEnd > day.AddDays(1) ? day.AddDays(1) : selEnd;
                        vm.Selected = TimelineBlock.Create(day, selStart, clipEnd);

                        if (isAuth && vm.PricePerHour is > 0)
                            vm.EstimatedTotal = Math.Round((decimal)(selEnd - selStart).TotalHours * vm.PricePerHour.Value, 2);
                    }
                }
            }

            if (!vm.IsHourly && isAuth)
            {
                var monthStart = new DateTime(day.Year, day.Month, 1);
                if (!string.IsNullOrWhiteSpace(month)
                    && DateTime.TryParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                {
                    monthStart = new DateTime(parsed.Year, parsed.Month, 1);
                }

                var thisMonth = new DateTime(BakuTime.Today.Year, BakuTime.Today.Month, 1);
                if (monthStart < thisMonth) monthStart = thisMonth;

                var daysInMonth = DateTime.DaysInMonth(monthStart.Year, monthStart.Month);
                var monthVm = new MonthTimelineVM { MonthStart = monthStart, Days = daysInMonth };

                var monthEnd = monthStart.AddDays(daysInMonth);
                var busyResponse = await client.GetAsync(
                    $"api/public/rooms/{id}/busy?date={monthStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}&days={daysInMonth}");
                if (busyResponse.IsSuccessStatusCode)
                {
                    var availability = await busyResponse.Content.ReadFromJsonAsync<RoomAvailabilityDto>(JsonOptions);
                    foreach (var slot in (availability?.BusySlots ?? new List<BusySlotDto>()).OrderBy(x => x.Start))
                    {
                        var st = slot.Start < monthStart ? monthStart : slot.Start;
                        var en = slot.End > monthEnd ? monthEnd : slot.End;
                        if (en <= st) continue;
                        monthVm.Busy.Add(MonthTimelineVM.Block(monthStart, daysInMonth, st, en));
                    }
                }

                vm.Month = monthVm;
            }

            var ratings = await GetRatingsAsync(client, new List<long> { id });
            ratings.TryGetValue(id, out var roomRating);
            vm.Rating = roomRating;

            var reviewsResponse = await client.GetAsync(
                $"api/public/reviews/rooms/{id}?page={Math.Max(1, reviewPage)}&pageSize=10");
            if (reviewsResponse.IsSuccessStatusCode)
            {
                vm.Reviews = await reviewsResponse.Content.ReadFromJsonAsync<PagedResultDto<PublicReviewDto>>(JsonOptions)
                             ?? vm.Reviews;
            }

            vm.Similar = await GetSimilarAsync(client, room);

            if (isAuth)
            {
                var eligibilityResponse = await client.GetAsync($"api/reviews/eligibility?roomId={id}");
                if (eligibilityResponse.IsSuccessStatusCode)
                    vm.Eligibility = await eligibilityResponse.Content.ReadFromJsonAsync<ReviewEligibilityDto>(JsonOptions);
            }

            return View(vm);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Review(long roomId, long bookingId, int rating, string? comment)
        {
            var back = (Url.Action("Details", "Rooms", new { id = roomId }) ?? "/Rooms") + "#reviews";

            if (rating < 1 || rating > 5)
            {
                TempData["ReviewError"] = "Qiymətləndirmə üçün 1-dən 5-ə qədər ulduz seç.";
                return Redirect(back);
            }

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.PostAsJsonAsync("api/reviews",
                new { bookingId, rating, comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim() }, JsonOptions);

            if (response.IsSuccessStatusCode)
                TempData["ReviewOk"] = "Rəyin üçün təşəkkür edirik!";
            else
                TempData["ReviewError"] = await ReadErrorAsync(response) ?? "Rəy göndərilərkən xəta baş verdi.";

            return Redirect(back);
        }

        private static async Task<List<SimilarRoomVM>> GetSimilarAsync(HttpClient client, PublicRoomDto room)
        {
            try
            {
                var response = await client.GetAsync($"api/public/rooms?type={room.Type}&pageSize=50");
                if (!response.IsSuccessStatusCode)
                    return new List<SimilarRoomVM>();

                var paged = await response.Content.ReadFromJsonAsync<PagedResultDto<PublicRoomDto>>(JsonOptions);
                var others = (paged?.Items ?? new List<PublicRoomDto>())
                    .Where(r => r.Id != room.Id && r.Type == room.Type)
                    .ToList();

                if (others.Count == 0)
                    return new List<SimilarRoomVM>();

                var ratings = await GetRatingsAsync(client, others.Select(r => r.Id).ToList());

                return others
                    .Select(r =>
                    {
                        ratings.TryGetValue(r.Id, out var rt);
                        return new SimilarRoomVM(r, rt);
                    })
                    .OrderByDescending(x => x.Rating is { Count: > 0 } ? x.Rating.Average : -1d)
                    .ThenByDescending(x => x.Rating?.Count ?? 0)
                    .ThenBy(x => x.Room.Name)
                    .Take(8)
                    .ToList();
            }
            catch
            {
                return new List<SimilarRoomVM>();
            }
        }

        private static async Task<Dictionary<long, RoomRatingDto>> GetRatingsAsync(HttpClient client, List<long> roomIds)
        {
            if (roomIds.Count == 0)
                return new Dictionary<long, RoomRatingDto>();

            var query = string.Join("&", roomIds.Distinct().Select(i => $"roomIds={i}"));
            var response = await client.GetAsync($"api/public/reviews/ratings?{query}");
            if (!response.IsSuccessStatusCode)
                return new Dictionary<long, RoomRatingDto>();

            var list = await response.Content.ReadFromJsonAsync<List<RoomRatingDto>>(JsonOptions)
                       ?? new List<RoomRatingDto>();
            return list.ToDictionary(x => x.RoomId);
        }

        private static List<TimelineBlock> BuildBlocks(IEnumerable<BusySlotDto> slots, DateTime day)
        {
            var dayStart = day.Date;
            var dayEnd = dayStart.AddDays(1);
            var blocks = new List<TimelineBlock>();

            foreach (var slot in slots.OrderBy(s => s.Start))
            {
                var start = slot.Start < dayStart ? dayStart : slot.Start;
                var end = slot.End > dayEnd ? dayEnd : slot.End;
                if (end <= start) continue;

                blocks.Add(TimelineBlock.Create(dayStart, start, end));
            }

            return blocks;
        }

        private static async Task<List<PublicFloorDto>> GetFloorsAsync(HttpClient client)
        {
            var response = await client.GetAsync("api/public/floors");
            if (!response.IsSuccessStatusCode)
                return new List<PublicFloorDto>();

            return await response.Content.ReadFromJsonAsync<List<PublicFloorDto>>(JsonOptions)
                   ?? new List<PublicFloorDto>();
        }

        private static async Task<List<EquipmentDto>> GetEquipmentAsync(HttpClient client)
        {
            var response = await client.GetAsync("api/equipment?page=1&pageSize=1000");
            if (!response.IsSuccessStatusCode)
                return new List<EquipmentDto>();

            var paged = await response.Content.ReadFromJsonAsync<PagedResultDto<EquipmentDto>>(JsonOptions);
            return paged?.Items ?? new List<EquipmentDto>();
        }

        private static async Task<Dictionary<long, RoomDto>> GetPricesAsync(HttpClient client)
        {
            var response = await client.GetAsync("api/rooms?page=1&pageSize=1000");
            if (!response.IsSuccessStatusCode)
                return new Dictionary<long, RoomDto>();

            var paged = await response.Content.ReadFromJsonAsync<PagedResultDto<RoomDto>>(JsonOptions);
            return (paged?.Items ?? new List<RoomDto>()).ToDictionary(r => r.Id);
        }

        private static async Task<string?> ReadErrorAsync(HttpResponseMessage response)
        {
            try
            {
                var error = await response.Content.ReadFromJsonAsync<PublicApiErrorDto>(JsonOptions);
                return string.IsNullOrWhiteSpace(error?.Error) ? null : error.Error;
            }
            catch
            {
                return null;
            }
        }
    }
}
