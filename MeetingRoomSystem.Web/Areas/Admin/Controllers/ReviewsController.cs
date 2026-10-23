using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.ViewModels.Admin.Reviews;

namespace MeetingRoomSystem.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ReviewsController : Controller
    {
        private const int PageSize = 15;

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly IHttpClientFactory _httpClientFactory;

        public ReviewsController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public async Task<IActionResult> Index(bool? hidden, int? rating, long? roomId, string? reviewer = null, string? text = null, int page = 1)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var url = $"api/reviews?page={Math.Max(1, page)}&pageSize={PageSize}";
            if (hidden.HasValue) url += $"&hidden={(hidden.Value ? "true" : "false")}";
            if (rating is >= 1 and <= 5) url += $"&rating={rating}";
            if (roomId is > 0) url += $"&roomId={roomId}";
            if (!string.IsNullOrWhiteSpace(reviewer)) url += $"&reviewer={Uri.EscapeDataString(reviewer.Trim())}";
            if (!string.IsNullOrWhiteSpace(text)) url += $"&text={Uri.EscapeDataString(text.Trim())}";

            var model = new AdminReviewsIndexVM { Hidden = hidden, Rating = rating, RoomId = roomId, Reviewer = reviewer, Text = text };

            var response = await client.GetAsync(url);
            if (response.IsSuccessStatusCode)
            {
                model.Result = await response.Content.ReadFromJsonAsync<PagedResultDto<AdminReviewDto>>(JsonOptions)
                               ?? model.Result;
            }
            else
            {
                TempData["Error"] = "Rəylər yüklənərkən xəta baş verdi.";
            }

            var roomsResponse = await client.GetAsync("api/rooms?pageSize=1000");
            if (roomsResponse.IsSuccessStatusCode)
            {
                model.Rooms = (await roomsResponse.Content.ReadFromJsonAsync<PagedResultDto<RoomDto>>(JsonOptions))?.Items
                              ?? new List<RoomDto>();
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetHidden(long id, bool hidden, string? returnUrl)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.PutAsync($"api/reviews/{id}/hidden?hidden={(hidden ? "true" : "false")}", null);

            if (response.IsSuccessStatusCode)
                TempData["Success"] = hidden ? "Rəy gizlədildi." : "Rəy yenidən göstərilir.";
            else
                TempData["Error"] = "Əməliyyat alınmadı.";

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            return RedirectToAction(nameof(Index));
        }
    }
}
