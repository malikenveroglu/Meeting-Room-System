using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomSystem.Web.Controllers
{
    public class SchemesController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
