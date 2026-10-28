using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.ViewModels.Accounts;
using System.Text.Json;
using MeetingRoomSystem.Web.Utilities.RateLimiting;

namespace MeetingRoomSystem.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public AccountController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            return View(new LoginVM { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [RateLimit("Login")]
        public async Task<IActionResult> Login(LoginVM model)
        {
            if (!ModelState.IsValid) return View(model);

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            HttpResponseMessage response;
            try
            {
                response = await client.PostAsJsonAsync("api/accounts/login", new
                {
                    UserName = model.UserName,
                    Password = model.Password
                });
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                ModelState.AddModelError(string.Empty, ServerUnavailableMessage);
                return View(model);
            }

            if (!response.IsSuccessStatusCode)
            {
                var error = await TryReadErrorAsync(response);
                ModelState.AddModelError(string.Empty, error ?? "İstifadəçi adı və ya parol yanlışdır.");
                return View(model);
            }

            var auth = await TryReadAuthAsync(response);
            if (auth == null)
            {
                ModelState.AddModelError(string.Empty, "Server cavabı gözlənilməyən formatdadır.");
                return View(model);
            }

            await SignInUserAsync(auth);

            return RedirectAfterLogin(model.ReturnUrl, auth.Role);
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [RateLimit("Register")]
        public async Task<IActionResult> Register(RegisterVM model)
        {
            if (!ModelState.IsValid) return View(model);

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            HttpResponseMessage response;
            try
            {
                response = await client.PostAsJsonAsync("api/accounts/register", new
                {
                    Name = model.Name,
                    Surname = model.Surname,
                    Username = model.Username,
                    Email = model.Email,
                    Company = model.Company,
                    Password = model.Password,
                    ConfirmPassword = model.ConfirmPassword
                });
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                ModelState.AddModelError(string.Empty, ServerUnavailableMessage);
                return View(model);
            }

            if (!response.IsSuccessStatusCode)
            {
                var error = await TryReadErrorAsync(response);
                ModelState.AddModelError(string.Empty, error ?? "Qeydiyyat alınmadı.");
                return View(model);
            }

            TempData["RegisterEmail"] = model.Email.Trim();
            return RedirectToAction(nameof(CheckEmail));
        }

        [HttpGet]
        public IActionResult CheckEmail()
        {
            var email = TempData.Peek("RegisterEmail") as string;
            if (string.IsNullOrEmpty(email)) return RedirectToAction(nameof(Register));

            return View(new CheckEmailVM { Email = email });
        }

        [HttpPost]
        [RateLimit("Resend")]
        public async Task<IActionResult> CheckEmail(CheckEmailVM model)
        {
            model.Info = null;
            if (!ModelState.IsValid) return View(model);

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            HttpResponseMessage response;
            try
            {
                response = await client.PostAsJsonAsync("api/accounts/resend-confirmation", new { Email = model.Email });
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                ModelState.AddModelError(string.Empty, ServerUnavailableMessage);
                return View(model);
            }

            if (!response.IsSuccessStatusCode)
            {
                var error = await TryReadErrorAsync(response);
                ModelState.AddModelError(string.Empty, error ?? "Email göndərilmədi.");
                return View(model);
            }

            model.Info = "Təsdiq linki yenidən göndərildi.";
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> ConfirmRegistration(string? token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return View(new ConfirmRegistrationVM { Error = "Təsdiq linki etibarsızdır." });

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            HttpResponseMessage response;
            try
            {
                response = await client.PostAsJsonAsync("api/accounts/confirm-registration", new { Token = token });
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                return View(new ConfirmRegistrationVM { Error = ServerUnavailableMessage });
            }

            if (!response.IsSuccessStatusCode)
            {
                var error = await TryReadErrorAsync(response);
                return View(new ConfirmRegistrationVM { Error = error ?? "Hesab təsdiqlənmədi." });
            }

            TempData["LoginInfo"] = "Hesabınız təsdiqləndi. İndi daxil ola bilərsiniz.";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordVM());
        }

        [HttpPost]
        [RateLimit("ForgotPassword")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordVM model)
        {
            model.Sent = false;
            if (!ModelState.IsValid) return View(model);

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            HttpResponseMessage response;
            try
            {
                response = await client.PostAsJsonAsync("api/accounts/forgot-password", new { Email = model.Email.Trim() });
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                ModelState.AddModelError(string.Empty, ServerUnavailableMessage);
                return View(model);
            }

            if (!response.IsSuccessStatusCode)
            {
                var error = await TryReadErrorAsync(response);
                ModelState.AddModelError(string.Empty, error ?? "Sorğu göndərilmədi.");
                return View(model);
            }

            // Email-in sistemdə olub-olmamasından asılı olmayaraq eyni cavab göstərilir.
            model.Sent = true;
            return View(model);
        }

        [HttpGet]
        public IActionResult ResetPassword(string? uid, string? token)
        {
            if (string.IsNullOrWhiteSpace(uid) || string.IsNullOrWhiteSpace(token))
                return View(new ResetPasswordVM { InvalidLink = true });

            return View(new ResetPasswordVM { UserId = uid, Token = token });
        }

        [HttpPost]
        [RateLimit("ResetPassword")]
        public async Task<IActionResult> ResetPassword(ResetPasswordVM model)
        {
            model.InvalidLink = false;
            if (!ModelState.IsValid) return View(model);

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            HttpResponseMessage response;
            try
            {
                response = await client.PostAsJsonAsync("api/accounts/reset-password", new
                {
                    UserId = model.UserId,
                    Token = model.Token,
                    NewPassword = model.NewPassword,
                    ConfirmNewPassword = model.ConfirmNewPassword
                });
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                ModelState.AddModelError(string.Empty, ServerUnavailableMessage);
                return View(model);
            }

            if (!response.IsSuccessStatusCode)
            {
                var error = await TryReadErrorAsync(response);
                ModelState.AddModelError(string.Empty, error ?? "Parol yenilənmədi.");
                return View(model);
            }

            TempData["LoginInfo"] = "Parolunuz yeniləndi. İndi yeni parolla daxil ola bilərsiniz.";
            return RedirectToAction(nameof(Login));
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Account");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        private const string ServerUnavailableMessage =
                "Server hazırda əlçatan deyil. Bir neçə dəqiqə sonra yenidən cəhd edin.";

        private static async Task<string?> TryReadErrorAsync(HttpResponseMessage response)
        {
            try
            {
                var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
                return error?.Error;
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
                return null;
            }
        }

        private IActionResult RedirectAfterLogin(string? returnUrl, string role)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Index", "Dashboard", new { area = "Admin" });

            return RedirectToAction("Index", "Home");
        }


        public const string AvatarClaim = "avatar_url";

        private async Task SignInUserAsync(ApiAuthResponse auth)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, auth.UserId),
                new(ClaimTypes.Name, auth.UserName),
                new(ClaimTypes.Role, auth.Role),
            };
            if (!string.IsNullOrWhiteSpace(auth.AvatarUrl))
                claims.Add(new Claim(AvatarClaim, auth.AvatarUrl));

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            var properties = new AuthenticationProperties
            {
                ExpiresUtc = GetTokenExpiry(auth.Token) ?? DateTimeOffset.UtcNow.AddHours(8)
            };
            properties.StoreTokens(new List<AuthenticationToken>
            {
                new() { Name = "access_token", Value = auth.Token }
            });

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme, principal, properties);
        }

        private static DateTimeOffset? GetTokenExpiry(string jwt)
        {
            try
            {
                var parts = jwt.Split('.');
                if (parts.Length != 3) return null;

                var payload = parts[1].Replace('-', '+').Replace('_', '/');
                payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');

                using var doc = JsonDocument.Parse(Convert.FromBase64String(payload));
                return doc.RootElement.TryGetProperty("exp", out var exp)
                    ? DateTimeOffset.FromUnixTimeSeconds(exp.GetInt64())
                    : null;
            }
            catch
            {
                return null;
            }
        }

        private static async Task<ApiAuthResponse?> TryReadAuthAsync(HttpResponseMessage response)
        {
            try
            {
                var auth = await response.Content.ReadFromJsonAsync<ApiAuthResponse>();
                if (auth == null
                    || string.IsNullOrEmpty(auth.UserId)
                    || string.IsNullOrEmpty(auth.UserName)
                    || string.IsNullOrEmpty(auth.Role)
                    || string.IsNullOrEmpty(auth.Token))
                    return null;

                return auth;
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
                return null;
            }
        }
    }
}