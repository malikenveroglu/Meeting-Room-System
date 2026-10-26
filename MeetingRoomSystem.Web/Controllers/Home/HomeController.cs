using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities.Enums;
using MeetingRoomSystem.Web.ViewModels.Home;

namespace MeetingRoomSystem.Web.Controllers
{
    public class HomeController : Controller
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private const int PopularRoomsCount = 4;

        private readonly IHttpClientFactory _httpClientFactory;

        public HomeController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public async Task<IActionResult> Index()
        {
            var vm = new HomeIndexVM();

            vm.TopRooms = await LoadTopRoomsAsync();
            vm.Events = await LoadUpcomingEventsAsync();

            return View(vm);
        }

        private const int HomeEventsCount = 3;

        private async Task<List<EventCardDto>> LoadUpcomingEventsAsync()
        {
            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                var response = await client.GetAsync("api/events");
                if (!response.IsSuccessStatusCode)
                    return new List<EventCardDto>();

                var all = await response.Content.ReadFromJsonAsync<List<EventCardDto>>(JsonOptions)
                          ?? new List<EventCardDto>();
                return all.Where(e => !e.IsPast).OrderBy(e => e.StartTime).Take(HomeEventsCount).ToList();
            }
            catch (Exception)
            {
                return new List<EventCardDto>();
            }
        }

        private async Task<List<TopRoomVM>> LoadTopRoomsAsync()
        {
            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");

                var topResponse = await client.GetAsync("api/public/reviews/top?take=20&minReviews=1");
                if (!topResponse.IsSuccessStatusCode)
                    return new List<TopRoomVM>();

                var top = await topResponse.Content.ReadFromJsonAsync<List<RoomRatingDto>>(JsonOptions)
                          ?? new List<RoomRatingDto>();
                if (top.Count == 0)
                    return new List<TopRoomVM>();

                var roomsResponse = await client.GetAsync("api/public/rooms?pageSize=50");
                if (!roomsResponse.IsSuccessStatusCode)
                    return new List<TopRoomVM>();

                var paged = await roomsResponse.Content.ReadFromJsonAsync<PagedResultDto<PublicRoomDto>>(JsonOptions);
                var rooms = (paged?.Items ?? new List<PublicRoomDto>())
                    .Where(r => r.Type != RoomType.Coworking)
                    .ToDictionary(r => r.Id);

                var result = new List<TopRoomVM>();
                foreach (var rating in top)
                {
                    if (rooms.TryGetValue(rating.RoomId, out var room))
                        result.Add(new TopRoomVM(room, rating));

                    if (result.Count == PopularRoomsCount)
                        break;
                }
                return result;
            }
            catch (Exception)
            {
                return new List<TopRoomVM>();
            }
        }

        [IgnoreAntiforgeryToken]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error(int? code)
        {
            ViewData["StatusCode"] = code;
            if (code is >= 400 and < 600)
                Response.StatusCode = code.Value;

            var exception = HttpContext.Features.Get<IExceptionHandlerFeature>()?.Error;
            ViewData["ApiUnavailable"] = exception is HttpRequestException or TaskCanceledException;
            return View();
        }
    }
}
