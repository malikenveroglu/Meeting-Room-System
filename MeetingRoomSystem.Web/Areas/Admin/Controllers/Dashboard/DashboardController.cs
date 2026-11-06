using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities.Enums;
using MeetingRoomSystem.Web.Utilities.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MeetingRoomSystem.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        public DashboardController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public async Task<IActionResult> Index(DateTime? dateFrom, DateTime? dateTo)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var roomsCountTask = client.GetAsync("api/rooms?pageSize=1");
            var floorsCountTask = client.GetAsync("api/floors?pageSize=1");
            var equipmentCountTask = client.GetAsync("api/equipment?pageSize=1");
            var usersCountTask = client.GetAsync("api/accounts?pageSize=1");

            await Task.WhenAll(roomsCountTask, floorsCountTask, equipmentCountTask, usersCountTask);

            var roomsCount = await ReadTotalCountAsync(await roomsCountTask);
            var floorsCount = await ReadTotalCountAsync(await floorsCountTask);
            var equipmentCount = await ReadTotalCountAsync(await equipmentCountTask);
            var usersCount = await ReadTotalCountAsync(await usersCountTask);

            var statsUrl = "api/analytics/dashboard";
            var statsParams = new List<string>();
            if (dateFrom.HasValue) statsParams.Add($"from={Uri.EscapeDataString(dateFrom.Value.ToString("o"))}");
            if (dateTo.HasValue) statsParams.Add($"to={Uri.EscapeDataString(dateTo.Value.ToEndOfDayParam())}");
            if (statsParams.Count > 0) statsUrl += "?" + string.Join("&", statsParams);

            var statsResponse = await client.GetAsync(statsUrl);
            var stats = statsResponse.IsSuccessStatusCode
                ? (await statsResponse.Content.ReadFromJsonAsync<DashboardSummaryDto>(JsonOptions))?.Summary
                : null;
            
            if (stats != null)
            {
                var eventUrl = "api/events/admin/revenue";
                var eventParams = new List<string>();
                if (dateFrom.HasValue) eventParams.Add($"from={Uri.EscapeDataString(dateFrom.Value.ToString("yyyy-MM-ddTHH:mm:ss"))}");
                if (dateTo.HasValue) eventParams.Add($"to={Uri.EscapeDataString(dateTo.Value.ToEndOfDayParam())}");
                if (eventParams.Count > 0) eventUrl += "?" + string.Join("&", eventParams);

                try
                {
                    var eventResponse = await client.GetAsync(eventUrl);
                    if (eventResponse.IsSuccessStatusCode)
                    {
                        var eventRevenue = await eventResponse.Content.ReadFromJsonAsync<EventRevenueDto>(JsonOptions);
                        if (eventRevenue != null)
                            stats = stats with { TotalRevenue = stats.TotalRevenue + eventRevenue.TotalOurShare };
                    }
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
                {
                }
            }

            var pendingResponse = await client.GetAsync("api/bookings?status=Pending&pageSize=1");

            ViewData["PendingCount"] = await ReadTotalCountAsync(pendingResponse);

            var changeRequested = 0;
            var changeAwaitingPayment = 0;
            var changeResponse = await client.GetAsync("api/bookings?hasChangeRequest=true&page=1&pageSize=100");
            if (changeResponse.IsSuccessStatusCode)
            {
                var changeResult = await changeResponse.Content.ReadFromJsonAsync<PagedResultDto<BookingDto>>(JsonOptions);
                foreach (var b in changeResult?.Items ?? new List<BookingDto>())
                {
                    if (b.PendingChange?.Status == BookingChangeStatus.Requested) changeRequested++;
                    else if (b.PendingChange?.Status == BookingChangeStatus.AwaitingPayment) changeAwaitingPayment++;
                }
            }
            ViewData["ChangeRequestedCount"] = changeRequested;
            ViewData["ChangeAwaitingPaymentCount"] = changeAwaitingPayment;
            ViewData["RoomsCount"] = roomsCount;
            ViewData["FloorsCount"] = floorsCount;
            ViewData["EquipmentCount"] = equipmentCount;
            ViewData["UsersCount"] = usersCount;
            ViewData["Stats"] = stats;
            ViewData["DateFrom"] = dateFrom;
            ViewData["DateTo"] = dateTo;

            return View();
        }

        private static async Task<int> ReadTotalCountAsync(HttpResponseMessage response)
        {
            if (!response.IsSuccessStatusCode) return 0;
            var result = await response.Content.ReadFromJsonAsync<PagedResultDto<object>>(JsonOptions);
            return result?.TotalCount ?? 0;
        }
    }
}