using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomSystem.Web.Controllers
{
    public class HomeController : Controller
    {
        // Landing page burda render olunacaq (statik hero + otaq statusu preview).
        // Otaq datasını Api-dan çəkmək 2-ci addımdan sonra bura əlavə olunacaq.
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Error()
        {
            return View();
        }
    }
}
