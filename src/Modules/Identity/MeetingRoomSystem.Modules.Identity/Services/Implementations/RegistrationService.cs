using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MeetingRoomSystem.Modules.Identity.Data;
using MeetingRoomSystem.Modules.Identity.DTOs;
using MeetingRoomSystem.Modules.Identity.Entities;
using MeetingRoomSystem.Modules.Identity.Options;
using MeetingRoomSystem.Modules.Identity.Services.Interfaces;
using MeetingRoomSystem.Shared.Email;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Identity.Services.Implementations
{
    internal class RegistrationService : IRegistrationService
    {
        private const string InvalidLinkMessage =
            "Təsdiq linki etibarsızdır və ya artıq istifadə olunub. Hesabınızı artıq təsdiqləmisinizsə, daxil olun.";
        private const string ExpiredLinkMessage =
            "Təsdiq linkinin vaxtı bitib. Zəhmət olmasa yenidən qeydiyyatdan keçin.";
        private const string UsernameTakenMessage =
            "Bu istifadəçi adı artıq mövcuddur.";
        private const string EmailTakenMessage =
            "Bu email ünvanı ilə hesab artıq mövcuddur.";

        private readonly IIdentityDbContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly IPasswordHasher<AppUser> _passwordHasher;
        private readonly IEmailSender _emailSender;
        private readonly RegistrationOptions _options;
        private readonly ILogger<RegistrationService> _logger;

        public RegistrationService(
            IIdentityDbContext context,
            UserManager<AppUser> userManager,
            IPasswordHasher<AppUser> passwordHasher,
            IEmailSender emailSender,
            IOptions<RegistrationOptions> options,
            ILogger<RegistrationService> logger)
        {
            _context = context;
            _userManager = userManager;
            _passwordHasher = passwordHasher;
            _emailSender = emailSender;
            _options = options.Value;
            _logger = logger;
        }

        public async Task<RegistrationPendingDto> StartAsync(RegisterDto request)
        {
            var email = request.Email.Trim();
            var username = request.Username.Trim();

            if (await _userManager.FindByNameAsync(username) != null)
                throw new ConflictException(UsernameTakenMessage);

            if (await _userManager.FindByEmailAsync(email) != null)
                throw new ConflictException(EmailTakenMessage);

            // İstifadəçi adı və email formatını hesab yaranmazdan əvvəl yoxlayırıq,
            // yoxsa istifadəçi emaili alıb linkə klikləyəndə xəta ilə qarşılaşar.
            var probe = new AppUser { UserName = username, Email = email };
            foreach (var validator in _userManager.UserValidators)
            {
                var validation = await validator.ValidateAsync(_userManager, probe);
                if (!validation.Succeeded)
                    throw new ConflictException(TranslateErrors(validation.Errors));
            }

            var normalizedEmail = _userManager.NormalizeEmail(email);

            // Eyni email ilə əvvəlki gözləyən qeydiyyat ləğv olunur, köhnə link etibarsız olur.
            await _context.PendingRegistrations
                .Where(p => p.NormalizedEmail == normalizedEmail)
                .ExecuteDeleteAsync();

            var now = DateTime.UtcNow;
            var token = GenerateToken();

            var pending = new PendingRegistration
            {
                Id = Guid.NewGuid(),
                Email = email,
                NormalizedEmail = normalizedEmail,
                Username = username,
                NormalizedUsername = _userManager.NormalizeName(username),
                Name = request.Name.Trim(),
                Surname = request.Surname.Trim(),
                Company = string.IsNullOrWhiteSpace(request.Company) ? null : request.Company.Trim(),
                PasswordHash = _passwordHasher.HashPassword(probe, request.Password),
                TokenHash = HashToken(token),
                CreatedAt = now,
                ExpiresAt = now.AddHours(_options.ExpiresInHours),
                LastSentAt = now,
                SendCount = 1,
            };

            _context.PendingRegistrations.Add(pending);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogWarning(ex, "Gözləyən qeydiyyat yazıla bilmədi: {Email}", email);
                throw new ConflictException("Qeydiyyat sorğusu emal olunmadı. Bir az sonra yenidən cəhd edin.");
            }

            await SendConfirmationEmailAsync(pending, token);

            return new RegistrationPendingDto(pending.Email, pending.ExpiresAt);
        }

        public async Task<ConfirmRegistrationResultDto> ConfirmAsync(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                throw new ArgumentException(InvalidLinkMessage);

            var tokenHash = HashToken(token.Trim());
            var pending = await _context.PendingRegistrations.FirstOrDefaultAsync(p => p.TokenHash == tokenHash);

            if (pending == null)
                throw new ArgumentException(InvalidLinkMessage);

            if (pending.ExpiresAt <= DateTime.UtcNow)
            {
                await RemovePendingAsync(pending);
                throw new ArgumentException(ExpiredLinkMessage);
            }

            // Linkə birinci klikləyən qalib olur: bu arada başqası həmin ad və ya emaillə hesab yarada bilərdi.
            if (await _userManager.FindByNameAsync(pending.Username) != null)
            {
                await RemovePendingAsync(pending);
                throw new ConflictException(
                    UsernameTakenMessage + " Fərqli istifadəçi adı ilə yenidən qeydiyyatdan keçin.");
            }

            if (await _userManager.FindByEmailAsync(pending.Email) != null)
            {
                await RemovePendingAsync(pending);
                throw new ConflictException(EmailTakenMessage + " Daxil olmağa cəhd edin.");
            }

            var user = new AppUser
            {
                Name = pending.Name,
                Surname = pending.Surname,
                UserName = pending.Username,
                Email = pending.Email,
                Company = pending.Company,
                EmailConfirmed = true,
                PasswordHash = pending.PasswordHash,
            };

            var result = await _userManager.CreateAsync(user);
            if (!result.Succeeded)
            {
                _logger.LogWarning("Təsdiqdən sonra hesab yaradıla bilmədi: {Errors}",
                    string.Join(", ", result.Errors.Select(e => e.Code)));

                await RemovePendingAsync(pending);
                throw new ConflictException(TranslateErrors(result.Errors) + " Yenidən qeydiyyatdan keçin.");
            }

            await _userManager.AddToRoleAsync(user, AppRoles.Employee);
            await RemovePendingAsync(pending);

            return new ConfirmRegistrationResultDto(user.UserName!);
        }

        public async Task<RegistrationPendingDto> ResendAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Email tələb olunur.");

            var trimmed = email.Trim();
            var normalizedEmail = _userManager.NormalizeEmail(trimmed);

            var pending = await _context.PendingRegistrations
                .FirstOrDefaultAsync(p => p.NormalizedEmail == normalizedEmail);

            if (pending == null)
                throw new NotFoundException("Bu email üçün gözləyən qeydiyyat tapılmadı. Yenidən qeydiyyatdan keçin.");

            var now = DateTime.UtcNow;

            if (pending.ExpiresAt <= now)
            {
                await RemovePendingAsync(pending);
                throw new NotFoundException(ExpiredLinkMessage);
            }

            if (await _userManager.FindByEmailAsync(pending.Email) != null)
            {
                await RemovePendingAsync(pending);
                throw new ConflictException(EmailTakenMessage + " Daxil olmağa cəhd edin.");
            }

            if (pending.SendCount >= _options.MaxSends)
                throw new ConflictException(
                    "Maksimum göndərmə sayına çatılıb. Linkin vaxtı bitəndən sonra yenidən qeydiyyatdan keçin.");

            var wait = pending.LastSentAt.AddSeconds(_options.ResendCooldownSeconds) - now;
            if (wait > TimeSpan.Zero)
                throw new ConflictException(
                    $"Növbəti göndərmə üçün {(int)Math.Ceiling(wait.TotalSeconds)} saniyə gözləyin.");

            // Yeni kod yaradılır, köhnə link etibarsız olur.
            var token = GenerateToken();
            pending.TokenHash = HashToken(token);
            pending.LastSentAt = now;
            pending.ExpiresAt = now.AddHours(_options.ExpiresInHours);
            pending.SendCount++;

            await _context.SaveChangesAsync();
            await SendConfirmationEmailAsync(pending, token);

            return new RegistrationPendingDto(pending.Email, pending.ExpiresAt);
        }

        private async Task SendConfirmationEmailAsync(PendingRegistration pending, string token)
        {
            var link = $"{_options.WebBaseUrl.TrimEnd('/')}/Account/ConfirmRegistration?token={Uri.EscapeDataString(token)}";
            var message = EmailTemplates.RegistrationConfirmation(pending.Email, pending.Name, link);
            await _emailSender.EnqueueAsync(message);
        }

        private async Task RemovePendingAsync(PendingRegistration pending)
        {
            _context.PendingRegistrations.Remove(pending);
            await _context.SaveChangesAsync();
        }

        private static string GenerateToken()
            => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

        private static string HashToken(string token)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

        private static string TranslateErrors(IEnumerable<IdentityError> errors)
        {
            var messages = errors.Select(e => e.Code switch
            {
                "DuplicateUserName" => UsernameTakenMessage,
                "DuplicateEmail" => EmailTakenMessage,
                "InvalidUserName" => "İstifadəçi adı yalnız hərf, rəqəm və - . _ @ + simvollarından ibarət ola bilər.",
                "InvalidEmail" => "Düzgün email daxil edin.",
                _ => e.Description,
            });

            return string.Join(" ", messages.Distinct());
        }
    }
}
