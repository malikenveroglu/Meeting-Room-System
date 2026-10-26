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
    [Authorize]
    public class ProfileTicketsController : Controller
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly IHttpClientFactory _httpClientFactory;

        public ProfileTicketsController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet("/Profile/Tickets")]
        public async Task<IActionResult> Index(long open = 0)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            HttpResponseMessage meResponse;
            try
            {
                meResponse = await client.GetAsync("api/accounts/me");
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                TempData["Error"] = "Server hazırda əlçatan deyil. Bir neçə dəqiqə sonra yenidən cəhd edin.";
                return RedirectToAction("Index", "Home");
            }

            if (meResponse.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Login", "Account");

            var user = meResponse.IsSuccessStatusCode
                ? await meResponse.Content.ReadFromJsonAsync<UserDto>(JsonOptions)
                : null;
            if (user == null)
            {
                TempData["Error"] = "Profil məlumatları yüklənmədi.";
                return RedirectToAction("Index", "Home");
            }

            var vm = new ProfileTicketsVM { OpenOrderId = open };
            vm.FillHeader(user.Name, user.Surname, user.Email, user.Company, "tickets");

            try
            {
                var response = await client.GetAsync("api/events/my-tickets");
                if (response.IsSuccessStatusCode)
                {
                    var tickets = (await response.Content.ReadFromJsonAsync<List<EventTicketDto>>(JsonOptions))
                                  ?? new List<EventTicketDto>();

                    var visible = tickets.Where(t => t.Status == "Paid" || t.Status == "Cancelled").ToList();

                    vm.Upcoming = visible.Where(t => !t.EventPast && !t.EventCancelled)
                        .OrderBy(t => t.StartTime).ThenBy(t => t.SeatLabel).ToList();
                    vm.Past = visible.Where(t => t.EventPast || t.EventCancelled)
                        .OrderByDescending(t => t.StartTime).ThenBy(t => t.SeatLabel).ToList();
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
    }
}
