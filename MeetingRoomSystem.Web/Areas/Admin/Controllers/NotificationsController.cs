using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.Models;

namespace MeetingRoomSystem.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class NotificationsController : Controller
    {
        private const int PageSize = 20;

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private readonly IHttpClientFactory _httpClientFactory;

        public NotificationsController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int page = 1, bool unreadOnly = false)
        {
            if (page < 1) page = 1;

            NotificationPageDto? result = null;
            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                var response = await client.GetAsync(
                    $"api/notifications?page={page}&pageSize={PageSize}&unreadOnly={unreadOnly.ToString().ToLowerInvariant()}");
                if (response.IsSuccessStatusCode)
                    result = await response.Content.ReadFromJsonAsync<NotificationPageDto>(JsonOptions);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            { }

            ViewData["UnreadOnly"] = unreadOnly;
            return View(result ?? new NotificationPageDto(new List<NotificationDto>(), page, PageSize, 0, 0));
        }
    }
}
