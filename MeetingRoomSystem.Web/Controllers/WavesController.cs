using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomSystem.Web.Controllers
{
    public class WavesController : Controller
    {
        [HttpGet]
        public IActionResult Index() => View();
    }
}
