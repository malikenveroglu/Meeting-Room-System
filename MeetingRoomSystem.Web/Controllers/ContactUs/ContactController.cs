using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.Utilities.RateLimiting;
using MeetingRoomSystem.Web.ViewModels.Contact;

namespace MeetingRoomSystem.Web.Controllers
{
    public class ContactController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<ContactController> _logger;

        public ContactController(IHttpClientFactory httpClientFactory, ILogger<ContactController> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Index()
        {
            var vm = new ContactVM { IsAuthenticated = User.Identity?.IsAuthenticated == true };
            if (vm.IsAuthenticated)
            {
                var name = User.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
                if (name.Contains('@')) vm.Email = name; else vm.FullName = name;
            }
            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize, RateLimit("Contact")]
        public async Task<IActionResult> Index(ContactVM model)
        {
            model.IsAuthenticated = true;
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                var response = await client.PostAsJsonAsync("api/contact", new
                {
                    fullName = model.FullName.Trim(),
                    email = model.Email.Trim(),
                    topic = model.Topic.Trim(),
                    message = model.Message.Trim()
                });

                if (response.IsSuccessStatusCode)
                {
                    TempData["ContactOk"] = "Mesajınız göndərildi. Tezliklə sizinlə əlaqə saxlayacağıq.";
                    return RedirectToAction(nameof(Index));
                }

                var body = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Əlaqə mesajı Api tərəfindən qəbul edilmədi: {Status} {Body}", (int)response.StatusCode, body);
                ModelState.AddModelError(string.Empty, $"Mesaj göndərilə bilmədi (Api cavabı: {(int)response.StatusCode}). Bir az sonra yenidən cəhd edin.");
                return View(model);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Əlaqə mesajı üçün Api-yə qoşulmaq alınmadı.");
            }

            ModelState.AddModelError(string.Empty, "Mesaj göndərilə bilmədi. Bir az sonra yenidən cəhd edin.");
            return View(model);
        }
    }
}
