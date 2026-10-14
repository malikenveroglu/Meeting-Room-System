using System.ComponentModel.DataAnnotations;
using MeetingRoomSystem.Shared.Email;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomSystem.Api.Controllers
{
    public class ContactRequest
    {
        [Required, StringLength(80)]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress, StringLength(120)]
        public string Email { get; set; } = string.Empty;

        [Required, StringLength(40)]
        public string Topic { get; set; } = string.Empty;

        [Required, StringLength(2000, MinimumLength = 10)]
        public string Message { get; set; } = string.Empty;
    }

    [ApiController]
    [Route("api/contact")]
    [Authorize]
    public class ContactController : ControllerBase
    {
        private readonly IEmailSender _emailSender;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ContactController> _logger;

        public ContactController(IEmailSender emailSender, IConfiguration configuration, ILogger<ContactController> logger)
        {
            _emailSender = emailSender;
            _configuration = configuration;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> Send([FromBody] ContactRequest request)
        {
            var adminEmail = _configuration["Notifications:AdminEmail"];
            if (string.IsNullOrWhiteSpace(adminEmail))
            {
                _logger.LogError("Notifications:AdminEmail ayarı boşdur, əlaqə mesajı göndərilə bilmədi.");
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "Mesaj hazırda göndərilə bilmir." });
            }

            var message = EmailTemplates.ContactMessageForAdmin(
                adminEmail.Trim(),
                request.FullName.Trim(),
                request.Email.Trim(),
                request.Topic.Trim(),
                request.Message.Trim());

            await _emailSender.EnqueueAsync(message);
            return Accepted(new { message = "Mesaj göndərildi." });
        }
    }
}
