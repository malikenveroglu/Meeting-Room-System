using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.Models;

namespace MeetingRoomSystem.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private const int PageSize = 10;

        public UsersController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search, int page = 1)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var url = $"api/accounts?page={page}&pageSize={PageSize}";
            if (!string.IsNullOrWhiteSpace(search)) url += $"&search={Uri.EscapeDataString(search)}";

            var result = new PagedResultDto<UserDto>(new List<UserDto>(), page, PageSize, 0);

            var response = await client.GetAsync(url);
            if (response.IsSuccessStatusCode)
            {
                result = await response.Content.ReadFromJsonAsync<PagedResultDto<UserDto>>(JsonOptions) ?? result;
            }
            else
            {
                TempData["Error"] = "İstifadəçilər yüklənərkən xəta baş verdi.";
            }

            ViewData["Search"] = search;
            return View(result);
        }
    }
}