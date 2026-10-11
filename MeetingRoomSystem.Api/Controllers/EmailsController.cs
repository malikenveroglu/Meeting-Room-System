using MeetingRoomSystem.Shared.Email;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomSystem.Api.Controllers
{
    public enum EmailTemplateKind
    {
        Test,
        RegistrationConfirmation,
        BookingRequestReceived,
        BookingApproved,
        BookingRejected,
        BookingCancelled,
        BookingCreatedByAdmin,
        BookingUpdatedByCustomer,
        BookingUpdatedByAdmin,
        NewBookingRequestForAdmin,
        PasswordChanged,
        BookingCancelledForAdmin,
        BookingChangeRequestForAdmin,
        BookingsCancelledSummary,
    }

    [ApiController]
    [Route("api/emails")]
    [Authorize(Roles = "Admin")]
    public class EmailsController : ControllerBase
    {
        private readonly IEmailSender _emailSender;
        private readonly IWebHostEnvironment _environment;
        private readonly IConfiguration _configuration;

        public EmailsController(IEmailSender emailSender, IWebHostEnvironment environment, IConfiguration configuration)
        {
            _emailSender = emailSender;
            _environment = environment;
            _configuration = configuration;
        }

        [HttpPost("test")]
        public async Task<IActionResult> SendTest([FromQuery] string to, [FromQuery] EmailTemplateKind template = EmailTemplateKind.Test)
        {
            if (!_environment.IsDevelopment())
                return NotFound();

            if (string.IsNullOrWhiteSpace(to) || !to.Contains('@'))
                return BadRequest(new { error = "Email ünvanı düzgün deyil." });

            var webUrl = (_configuration["WebClientUrl"] ?? "https://localhost:7100").TrimEnd('/');
            var booking = new BookingEmailInfo("Konfrans otağı A", "15.10.2026", "10:00 – 12:00", "Həftəlik planlaşdırma",
                new[] { "Aysel Məmmədova", "Rəşad Əliyev", "Nigar Hüseynova" });
            var newVersion = booking with { Price = 166.67m };
            var oldVersion = new BookingEmailInfo("Konfrans otağı B", "14.10.2026", "09:00 – 10:00", "Həftəlik planlaşdırma",
                new[] { "Aysel Məmmədova", "Rəşad Əliyev" }, 233.33m);

            var message = template switch
            {
                EmailTemplateKind.RegistrationConfirmation => EmailTemplates.RegistrationConfirmation(to, "Malik", $"{webUrl}/Account/ConfirmRegistration?token=NUMUNE"),
                EmailTemplateKind.BookingRequestReceived => EmailTemplates.BookingRequestReceived(to, "Malik", booking),
                EmailTemplateKind.BookingApproved => EmailTemplates.BookingApproved(to, "Malik", booking),
                EmailTemplateKind.BookingRejected => EmailTemplates.BookingRejected(to, "Malik", booking, "Həmin vaxtda otaq texniki xidmətdədir."),
                EmailTemplateKind.BookingCancelled => EmailTemplates.BookingCancelled(to, "Malik", booking, "Həmin vaxtda otaq texniki xidmətdədir."),
                EmailTemplateKind.BookingCreatedByAdmin => EmailTemplates.BookingCreatedByAdmin(to, "Malik", booking),
                EmailTemplateKind.BookingUpdatedByCustomer => EmailTemplates.BookingUpdated(to, "Malik", newVersion, editedByAdmin: false, awaitingApproval: true, previous: oldVersion),
                EmailTemplateKind.BookingUpdatedByAdmin => EmailTemplates.BookingUpdated(to, "Malik", newVersion, editedByAdmin: true, awaitingApproval: false, previous: oldVersion),
                EmailTemplateKind.NewBookingRequestForAdmin => EmailTemplates.NewBookingRequestForAdmin(to, "Malik", booking, $"{webUrl}/Admin"),
                EmailTemplateKind.PasswordChanged => EmailTemplates.PasswordChanged(to, "Malik"),
                EmailTemplateKind.BookingCancelledForAdmin => EmailTemplates.BookingCancelledForAdmin(to, "Malik", booking),
                EmailTemplateKind.BookingChangeRequestForAdmin => EmailTemplates.BookingChangeRequestForAdmin(to, "Malik", newVersion, oldVersion, $"{webUrl}/Admin/Bookings"),
                EmailTemplateKind.BookingsCancelledSummary => EmailTemplates.BookingsCancelledSummary(to, "Malik", new[] { booking, booking }, "İstifadəçi hesabı müvəqqəti bağlanıb."),
                _ => EmailTemplates.Test(to),
            };

            await _emailSender.EnqueueAsync(message);
            return Accepted(new { message = "Email növbəyə əlavə edildi.", template = template.ToString(), to });
        }
    }
}
