using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities;

namespace MeetingRoomSystem.Web.Controllers
{
    [Authorize]
    public class NotificationsController : Controller
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private readonly IHttpClientFactory _httpClientFactory;

        public NotificationsController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public async Task<IActionResult> Summary()
        {
            Response.Headers["Cache-Control"] = "no-store";

            NotificationSummaryDto? summary = null;
            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                var response = await client.GetAsync("api/notifications/summary");
                if (response.IsSuccessStatusCode)
                    summary = await response.Content.ReadFromJsonAsync<NotificationSummaryDto>(JsonOptions);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            { }

            summary ??= new NotificationSummaryDto(0, new List<NotificationDto>());

            return Json(new
            {
                unread = summary.Unread,
                items = summary.Items.Select(n => new
                {
                    id = n.Id,
                    title = n.Title,
                    body = n.Body,
                    isRead = n.IsRead,
                    when = FormatWhen(n.CreatedAt),
                    href = OpenUrl(n),
                }),
            });
        }


        [HttpGet]
        public async Task<IActionResult> Open(long id, string? to)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                await client.PostAsync($"api/notifications/{id}/read", null);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            { }

            return Redirect(!string.IsNullOrEmpty(to) && Url.IsLocalUrl(to) ? to : ListUrl());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ReadAll(string? returnUrl)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                await client.PostAsync("api/notifications/read-all", null);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            { }

            return Redirect(!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : ListUrl());
        }

        private string ListUrl() => User.IsInRole("Admin") ? "/Admin/Notifications" : "/Profile/Notifications";

        private string OpenUrl(NotificationDto n) =>
            Url.Action("Open", "Notifications", new { area = "", id = n.Id, to = n.Url ?? ListUrl() }) ?? ListUrl();

        private static string FormatWhen(DateTime utc) =>
            BookingDisplay.UtcToBaku(utc).ToString("dd.MM.yyyy HH:mm");
    }
}
