using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomSystem.Web.Controllers
{
    [Authorize]
    public class WavesController : Controller
    {
        [HttpGet]
        public IActionResult Index() => View();
    }
}
