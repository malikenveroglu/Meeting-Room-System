using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.ViewModels.Profiles;
using MeetingRoomSystem.Web.Utilities.RateLimiting;

namespace MeetingRoomSystem.Web.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private const string ServerUnavailableMessage =
            "Server hazırda əlçatan deyil. Bir neçə dəqiqə sonra yenidən cəhd edin.";

        private readonly IHttpClientFactory _httpClientFactory;

        public ProfileController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            HttpResponseMessage response;
            try
            {
                response = await client.GetAsync("api/accounts/me");
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                ModelState.AddModelError(string.Empty, ServerUnavailableMessage);
                return View(new ProfileEditVM());
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Login", "Account");

            var user = response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<UserDto>()
                : null;

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Profil məlumatları yüklənmədi.");
                return View(new ProfileEditVM());
            }

            return View(new ProfileEditVM
            {
                Email = user.Email,
                Name = user.Name,
                Surname = user.Surname,
                Company = user.Company
            });
        }

        [HttpPost]
        public async Task<IActionResult> Index(ProfileEditVM model)
        {
            if (!ModelState.IsValid) return View(model);

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            HttpResponseMessage response;
            try
            {
                response = await client.PutAsJsonAsync("api/accounts/me", new
                {
                    Name = model.Name,
                    Surname = model.Surname,
                    Company = model.Company
                });
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                ModelState.AddModelError(string.Empty, ServerUnavailableMessage);
                return View(model);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Login", "Account");

            if (!response.IsSuccessStatusCode)
            {
                var error = await TryReadErrorAsync(response);
                ModelState.AddModelError(string.Empty, error ?? "Profil yenilənmədi.");
                return View(model);
            }

            TempData["Success"] = "Profil məlumatları yeniləndi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordVM());
        }

        [HttpPost]
        [RateLimit("ChangePassword")]
        public async Task<IActionResult> ChangePassword(ChangePasswordVM model)
        {
            if (!ModelState.IsValid) return View(model);

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            HttpResponseMessage response;
            try
            {
                response = await client.PutAsJsonAsync("api/accounts/me/password", new
                {
                    CurrentPassword = model.CurrentPassword,
                    NewPassword = model.NewPassword,
                    ConfirmNewPassword = model.ConfirmNewPassword
                });
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                ModelState.AddModelError(string.Empty, ServerUnavailableMessage);
                return View(model);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Login", "Account");

            if (!response.IsSuccessStatusCode)
            {
                var error = await TryReadErrorAsync(response);
                ModelState.AddModelError(string.Empty, error ?? "Parol dəyişdirilmədi.");
                return View(new ChangePasswordVM());
            }

            TempData["Success"] = "Parol uğurla dəyişdirildi.";
            return RedirectToAction(nameof(Index));
        }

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
    }
}