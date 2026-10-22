using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomSystem.Web.Controllers
{
    [Authorize]
    public class SchemesController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
