using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MeetingRoomSystem.Modules.Identity.DTOs;
using MeetingRoomSystem.Modules.Identity.Entities;
using MeetingRoomSystem.Modules.Identity.Options;
using MeetingRoomSystem.Modules.Identity.Services.Interfaces;
using MeetingRoomSystem.Shared.Email;

namespace MeetingRoomSystem.Modules.Identity.Services.Implementations
{
    internal class PasswordResetService : IPasswordResetService
    {
        private const string InvalidLinkMessage =
            "Link etibarsızdır, vaxtı bitib və ya artıq istifadə olunub. Yeni link istəyin.";

        private readonly UserManager<AppUser> _userManager;
        private readonly IEmailSender _emailSender;
        private readonly IMemoryCache _cache;
        private readonly PasswordResetOptions _options;
        private readonly RegistrationOptions _registrationOptions;
        private readonly ILogger<PasswordResetService> _logger;

        public PasswordResetService(
            UserManager<AppUser> userManager,
            IEmailSender emailSender,
            IMemoryCache cache,
            IOptions<PasswordResetOptions> options,
            IOptions<RegistrationOptions> registrationOptions,
            ILogger<PasswordResetService> logger)
        {
            _userManager = userManager;
            _emailSender = emailSender;
            _cache = cache;
            _options = options.Value;
            _registrationOptions = registrationOptions.Value;
            _logger = logger;
        }

        public async Task RequestAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Email tələb olunur.");

            var user = await _userManager.FindByEmailAsync(email.Trim());
            if (user == null || user.IsDeleted || UserBlocking.IsBlocked(user) || string.IsNullOrWhiteSpace(user.Email))
            {
                _logger.LogInformation("Parol bərpası sorğusu: uyğun hesab tapılmadı.");
                return;
            }

            var cooldownKey = $"pwreset:{user.Id}";
            if (_cache.TryGetValue(cooldownKey, out _))
                return;

            _cache.Set(cooldownKey, true, TimeSpan.FromSeconds(_options.CooldownSeconds));

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var encoded = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

            var link = $"{_registrationOptions.WebBaseUrl.TrimEnd('/')}/Account/ResetPassword"
                     + $"?uid={Uri.EscapeDataString(user.Id)}&token={encoded}";

            await _emailSender.EnqueueAsync(
                EmailTemplates.PasswordReset(user.Email, user.Name, link, _options.ExpiresInMinutes));
        }

        public async Task ResetAsync(ResetPasswordRequest request)
        {
            var user = await _userManager.FindByIdAsync(request.UserId);
            if (user == null || user.IsDeleted || UserBlocking.IsBlocked(user))
                throw new ArgumentException(InvalidLinkMessage);

            string token;
            try
            {
                token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Token));
            }
            catch (FormatException)
            {
                throw new ArgumentException(InvalidLinkMessage);
            }

            var result = await _userManager.ResetPasswordAsync(user, token, request.NewPassword);
            if (!result.Succeeded)
            {
                if (result.Errors.Any(e => e.Code == "InvalidToken"))
                    throw new ArgumentException(InvalidLinkMessage);

                throw new ArgumentException(string.Join(" ", result.Errors.Select(e => e.Description)));
            }

            await _userManager.ResetAccessFailedCountAsync(user);
            await _userManager.SetLockoutEndDateAsync(user, null);

            if (!string.IsNullOrWhiteSpace(user.Email))
                await _emailSender.EnqueueAsync(EmailTemplates.PasswordChanged(user.Email, user.Name));
        }
    }
}
