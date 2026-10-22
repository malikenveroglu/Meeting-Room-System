using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.Utilities;

namespace MeetingRoomSystem.Web.Controllers
{
    [Authorize]
    public class RulesController : Controller
    {
        [HttpGet]
        public IActionResult Index() => View(RulesContent.Sections);
    }
}
