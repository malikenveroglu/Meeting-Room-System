using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities;
using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class CalendarController : Controller
    {
        private const int ApiPageSize = 100;
        private const int MaxPages = 20;

        private static readonly string[] RoomPalette =
        {
            "#2563eb", "#16a34a", "#dc2626", "#9333ea", "#ea580c", "#0891b2",
            "#a16207", "#db2777", "#4f46e5", "#059669", "#b45309", "#7c3aed"
        };

        private static readonly JsonSerializerOptions ApiJsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private static readonly JsonSerializerOptions EventJsonOptions = new(JsonSerializerDefaults.Web);

        private readonly IHttpClientFactory _httpClientFactory;

        public CalendarController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public static string ColorForRoom(long roomId)
            => RoomPalette[(int)(Math.Abs(roomId) % RoomPalette.Length)];

        [HttpGet]
        public async Task<IActionResult> Index(long? roomId)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var roomsResponse = await client.GetAsync("api/rooms?pageSize=1000");
            var rooms = roomsResponse.IsSuccessStatusCode
                ? (await roomsResponse.Content.ReadFromJsonAsync<PagedResultDto<RoomDto>>(ApiJsonOptions))?.Items ?? new List<RoomDto>()
                : new List<RoomDto>();

            // Coworking təqvimdə göstərilmir: oradakı abunəliklər otağı "dolu" kimi göstərir, halbuki yer sayına görə idarə olunur.
            rooms = rooms.Where(r => r.Type != RoomType.Coworking).ToList();

            ViewData["Rooms"] = rooms;
            ViewData["RoomId"] = roomId;
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Events(DateTime start, DateTime end, long? roomId, RoomType? roomType, bool includeCancelled = false, bool includeEvents = true)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var all = new List<BookingDto>();

            HashSet<long>? typeRoomIds = null;
            if (roomType.HasValue)
            {
                var roomsResponse = await client.GetAsync($"api/rooms?type={(int)roomType.Value}&pageSize=1000");
                if (!roomsResponse.IsSuccessStatusCode)
                    return StatusCode((int)roomsResponse.StatusCode, new { error = "Otaqlar yüklənmədi." });

                var typeRooms = (await roomsResponse.Content.ReadFromJsonAsync<PagedResultDto<RoomDto>>(ApiJsonOptions))?.Items
                                ?? new List<RoomDto>();
                typeRoomIds = typeRooms.Select(r => r.Id).ToHashSet();
            }

            for (var page = 1; page <= MaxPages; page++)
            {
                var url = $"api/bookings?dateFrom={Uri.EscapeDataString(start.ToString("o"))}" +
                          $"&dateTo={Uri.EscapeDataString(end.ToString("o"))}" +
                          $"&sortAscending=true&page={page}&pageSize={ApiPageSize}";
                if (roomId is > 0) url += $"&roomId={roomId}";

                var response = await client.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                    return StatusCode((int)response.StatusCode, new { error = "Bronlar yüklənmədi." });

                var result = await response.Content.ReadFromJsonAsync<PagedResultDto<BookingDto>>(ApiJsonOptions);
                if (result == null || result.Items.Count == 0)
                    break;

                all.AddRange(result.Items);
                if (all.Count >= result.TotalCount)
                    break;
            }

            all = all.Where(b => !BookingDisplay.IsCoworkingSubscription(b)).ToList();

            if (typeRoomIds != null)
                all = all.Where(b => typeRoomIds.Contains(b.RoomId)).ToList();

            if (!includeCancelled)
                all = all.Where(b => b.Status is BookingStatus.Confirmed or BookingStatus.Pending or BookingStatus.AwaitingPayment).ToList();

            var bakuNow = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku"));

            var events = all.Select(b =>
            {
                var inactive = b.Status is BookingStatus.Cancelled or BookingStatus.Rejected or BookingStatus.PaymentExpired;
                var pending = b.Status is BookingStatus.Pending or BookingStatus.AwaitingPayment;
                var color = inactive ? "#adb5bd" : pending ? "#ffc107" : ColorForRoom(b.RoomId);

                return new
                {
                    id = b.Id.ToString(),
                    title = $"{b.RoomName} — {b.Title}",
                    start = b.StartTime,
                    end = b.EndTime,
                    backgroundColor = color,
                    borderColor = color,
                    classNames = inactive ? new[] { "fc-event-cancelled" }
                                 : pending ? new[] { "fc-event-pending" }
                                 : Array.Empty<string>(),
                    textColor = pending ? "#212529" : "#ffffff",
                    extendedProps = new
                    {
                        code = b.Code,
                        roomName = b.RoomName,
                        bookingTitle = b.Title,
                        organiserName = b.OrganiserName,
                        status = b.Status.ToString(),
                        typeLabel = b.Type == BookingType.Hourly ? "Saatlıq" : "Aylıq",
                        price = b.TotalPrice.ToString("N2"),
                        participants = b.Participants?.Count ?? 0,
                        isPast = b.EndTime < bakuNow,
                        isOngoing = b.StartTime <= bakuNow && b.EndTime >= bakuNow
                    }
                };
            }).ToList();

            var calendarItems = events.Cast<object>().ToList();

            if (includeEvents)
                calendarItems.AddRange(await LoadEventItemsAsync(client, start, end, roomId, roomType, includeCancelled));

            return Json(calendarItems, EventJsonOptions);
        }

        /// <summary>
        /// Tədbirlər bron siyahısında yoxdur (zalı bağlayan bron gizlədilir), ona görə təqvimə ayrıca əlavə olunur.
        /// Xəta olsa bronlar yenə göstərilir.
        /// </summary>
        private async Task<List<object>> LoadEventItemsAsync(
            HttpClient client, DateTime start, DateTime end, long? roomId, RoomType? roomType, bool includeCancelled)
        {
            var items = new List<object>();
            if (roomType.HasValue && roomType.Value != RoomType.ConferenceHall) return items;

            try
            {
                var found = new List<AdminEventListItemDto>();
                for (var page = 1; page <= MaxPages; page++)
                {
                    var url = $"api/events/admin?from={Uri.EscapeDataString(start.AddDays(-1).ToString("yyyy-MM-ddTHH:mm:ss"))}" +
                              $"&to={Uri.EscapeDataString(end.ToString("yyyy-MM-ddTHH:mm:ss"))}&page={page}&pageSize=100";

                    var response = await client.GetAsync(url);
                    if (!response.IsSuccessStatusCode) return items;

                    var result = await response.Content.ReadFromJsonAsync<AdminEventListDto>(ApiJsonOptions);
                    if (result == null || result.Items.Count == 0) break;

                    found.AddRange(result.Items);
                    if (found.Count >= result.TotalCount) break;
                }

                var bakuNow = TimeZoneInfo.ConvertTimeFromUtc(
                    DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku"));

                foreach (var e in found)
                {
                    if (e.EndTime <= start || e.StartTime >= end) continue;
                    if (roomId is > 0 && e.RoomId != roomId) continue;

                    var cancelled = e.Status == "Cancelled";
                    if (cancelled && !includeCancelled) continue;

                    var draft = e.Status == "Draft";
                    var color = cancelled ? "#adb5bd" : draft ? "#ffc107" : "#0d9488";
                    var bookingTitle = $"Tədbir {e.Code}: {e.Title}";

                    items.Add(new
                    {
                        id = "ev-" + e.Id,
                        title = $"{e.HallName} — {bookingTitle}",
                        start = e.StartTime,
                        end = e.EndTime,
                        backgroundColor = color,
                        borderColor = color,
                        classNames = cancelled ? new[] { "fc-event-ev", "fc-event-cancelled" }
                                     : draft ? new[] { "fc-event-ev", "fc-event-pending" }
                                     : new[] { "fc-event-ev" },
                        textColor = draft ? "#212529" : "#ffffff",
                        extendedProps = new
                        {
                            isEvent = true,
                            code = e.Code,
                            roomName = e.HallName,
                            bookingTitle,
                            organiserName = string.Empty,
                            status = e.Status,
                            category = e.Category,
                            sold = e.Sold,
                            capacity = e.Capacity,
                            eventUrl = Url.Action("Details", "Events", new { area = "Admin", id = e.Id }),
                            isPast = e.EndTime < bakuNow,
                            isOngoing = e.StartTime <= bakuNow && e.EndTime >= bakuNow
                        }
                    });
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
            }

            return items;
        }

        [HttpPost]
        public async Task<IActionResult> Cancel(long id, string? reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
                return StatusCode(400, new { success = false, error = "Ləğv səbəbi tələb olunur." });

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.DeleteAsync($"api/bookings/{id}?reason={Uri.EscapeDataString(reason.Trim())}");

            if (response.IsSuccessStatusCode)
                return Json(new { success = true });

            var error = await TryReadErrorAsync(response) ?? "Bron ləğv edilərkən xəta baş verdi.";
            return StatusCode((int)response.StatusCode, new { success = false, error });
        }

        private async Task<string?> TryReadErrorAsync(HttpResponseMessage response)
        {
            try
            {
                var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(ApiJsonOptions);
                return error?.Error;
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
                return null;
            }
        }
    }
}