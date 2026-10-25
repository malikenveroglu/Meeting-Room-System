using System.Globalization;
using System.Text.RegularExpressions;
using MeetingRoomSystem.Api.Logging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomSystem.Api.Controllers
{
    [ApiController]
    [Route("api/logs")]
    [Authorize(Roles = "Admin")]
    public class LogsController : ControllerBase
    {
        private static readonly Regex ValidId = new("^[A-Za-z0-9-]{6,64}$", RegexOptions.Compiled);

        private readonly IWebHostEnvironment _environment;

        public LogsController(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        [HttpGet]
        public IActionResult Get(
            [FromQuery] string? date,
            [FromQuery] string? level,
            [FromQuery] string? user,
            [FromQuery] string? search,
            [FromQuery] string? requestId,
            [FromQuery] bool onlyRequests = false,
            [FromQuery] bool onlyBusiness = false,
            [FromQuery] int take = 300)
        {
            var day = DateOnly.FromDateTime(DateTime.Now);
            if (!string.IsNullOrWhiteSpace(date) &&
                !DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day))
                return BadRequest(new { error = "Tarix düzgün deyil." });

            if (!string.IsNullOrWhiteSpace(requestId) && !ValidId.IsMatch(requestId.Trim()))
                return BadRequest(new { error = "Sorğu ID düzgün deyil." });

            var query = new LogQuery(day, level, user, search, requestId, onlyRequests, take, onlyBusiness);
            var page = LogFileReader.Read(Path.Combine(_environment.ContentRootPath, "logs"), "api", query);
            return Ok(page);
        }
    }
}
