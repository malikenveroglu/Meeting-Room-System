using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.ViewModels.Accounts;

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
        public async Task<IActionResult> Login(LoginVM model)
        {
            if (!ModelState.IsValid) return View(model);

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.PostAsJsonAsync("api/accounts/login", new
            {
                UserName = model.UserName,
                Password = model.Password
            });

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
                ModelState.AddModelError(string.Empty, error?.Error ?? "İstifadəçi adı və ya parol yanlışdır.");
                return View(model);
            }

            var auth = await response.Content.ReadFromJsonAsync<ApiAuthResponse>();
            if (auth == null)
            {
                ModelState.AddModelError(string.Empty, "Server cavabı gözlənilməyən formatdadır.");
                return View(model);
            }

            await SignInUserAsync(auth);

            return RedirectAfterLogin(model.ReturnUrl, auth.Role);
        }

        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterVM model)
        {
            if (!ModelState.IsValid) return View(model);

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.PostAsJsonAsync("api/accounts/register", new
            {
                Name = model.Name,
                Surname = model.Surname,
                Username = model.Username,
                Email = model.Email,
                Password = model.Password,
                ConfirmPassword = model.ConfirmPassword
            });

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
                ModelState.AddModelError(string.Empty, error?.Error ?? "Qeydiyyat alınmadı.");
                return View(model);
            }

            var auth = await response.Content.ReadFromJsonAsync<ApiAuthResponse>();
            if (auth != null)
                await SignInUserAsync(auth);

            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Account");
        }

        public IActionResult AccessDenied()
        {
            return View();
        }

        private IActionResult RedirectAfterLogin(string? returnUrl, string role)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Index", "Dashboard", new { area = "Admin" });

            return RedirectToAction("Index", "Home");
        }


        private async Task SignInUserAsync(ApiAuthResponse auth)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, auth.UserId),
                new(ClaimTypes.Name, auth.UserName),
                new(ClaimTypes.Role, auth.Role),
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            var properties = new AuthenticationProperties();
            properties.StoreTokens(new List<AuthenticationToken>
            {
                new() { Name = "access_token", Value = auth.Token }
            });

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme, principal, properties);
        }
    }
}