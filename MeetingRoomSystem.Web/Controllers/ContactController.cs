using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.ViewModels.Contact;

namespace MeetingRoomSystem.Web.Controllers
{
    public class ContactController : Controller
    {
        private readonly ILogger<ContactController> _logger;

        public ContactController(ILogger<ContactController> logger)
        {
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

        [HttpPost, ValidateAntiForgeryToken, Authorize]
        public IActionResult Index(ContactVM model)
        {
            model.IsAuthenticated = true;
            if (!ModelState.IsValid)
                return View(model);

            _logger.LogInformation("Əlaqə mesajı: {Name} <{Email}> [{Topic}] {Message}",
                model.FullName, model.Email, model.Topic, model.Message);

            TempData["ContactOk"] = "Mesajınız göndərildi. Tezliklə sizinlə əlaqə saxlayacağıq.";
            return RedirectToAction(nameof(Index));
        }
    }
}
