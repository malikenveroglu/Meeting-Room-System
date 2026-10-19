using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities;
using MeetingRoomSystem.Web.Utilities.Enums;
using MeetingRoomSystem.Web.Utilities.RateLimiting;
using MeetingRoomSystem.Web.ViewModels.Profiles;

namespace MeetingRoomSystem.Web.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private const string ServerUnavailableMessage =
            "Server hazırda əlçatan deyil. Bir neçə dəqiqə sonra yenidən cəhd edin.";

        private const int PageSize = 10;

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public ProfileController(IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        private int FullRefundHours =>
            int.TryParse(_configuration["Payments:FullRefundHours"], out var v) && v >= 0 ? v : 24;


        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var (user, failure) = await LoadUserAsync(client);
            if (failure != null) return failure;

            var vm = new ProfileOverviewVM { FullRefundHours = FullRefundHours, NowBaku = BakuTime.Now };
            vm.FillHeader(user!.Name, user.Surname, user.Email, user.Company, "overview");

            var upcoming = await GetJsonAsync<PagedResultDto<BookingDto>>(
                client, "api/bookings/my?upcomingOnly=true&sortAscending=true&page=1&pageSize=100");

            var active = (upcoming?.Items ?? new List<BookingDto>())
                .Where(b => BookingDisplay.IsActive(b, vm.NowBaku))
                .OrderBy(b => b.StartTime)
                .ToList();

            vm.UpcomingCount = active.Count;
            vm.Upcoming = active.Take(5).ToList();
            vm.AwaitingCount = active.Count(b => b.Status == BookingStatus.AwaitingPayment);

            vm.AwaitingPayment = active
                .Where(b => BookingDisplay.IsAwaitingPayment(b, DateTime.UtcNow))
                .OrderBy(b => b.PaymentDueAt)
                .FirstOrDefault();
            if (vm.AwaitingPayment != null)
                vm.AwaitingSeconds = BookingDisplay.SecondsLeft(vm.AwaitingPayment, DateTime.UtcNow);

            var monthStart = new DateTime(vm.NowBaku.Year, vm.NowBaku.Month, 1);
            var month = await GetJsonAsync<MyPaymentsDto>(
                client, $"api/payments/my?status=Paid&dateFrom={monthStart:yyyy-MM-dd}&page=1&pageSize=1");
            vm.PaidThisMonth = month?.TotalPaid ?? 0m;
            vm.PaidThisMonthCount = month?.TotalCount ?? 0;

            var recent = await GetJsonAsync<MyPaymentsDto>(client, "api/payments/my?page=1&pageSize=5");
            vm.RecentPayments = recent?.Items ?? new List<PaymentListItemDto>();

            return View(vm);
        }


        [HttpGet("/MyBookings")]
        public IActionResult MyBookings() => RedirectToAction(nameof(Bookings));

        [HttpGet]
        public async Task<IActionResult> Bookings(
            BookingStatus? status, DateTime? dateFrom, DateTime? dateTo, string? search, int page = 1)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var (user, failure) = await LoadUserAsync(client);
            if (failure != null) return failure;

            if (page < 1) page = 1;

            var vm = new ProfileBookingsVM
            {
                Status = status,
                DateFrom = dateFrom,
                DateTo = dateTo,
                Search = search,
                FullRefundHours = FullRefundHours,
                NowBaku = BakuTime.Now,
            };
            vm.FillHeader(user!.Name, user.Surname, user.Email, user.Company, "bookings");

            var qs = new List<string> { $"page={page}", $"pageSize={PageSize}" };
            if (status.HasValue) qs.Add($"status={status.Value}");
            if (dateFrom.HasValue) qs.Add($"dateFrom={dateFrom.Value:yyyy-MM-dd}");
            if (dateTo.HasValue) qs.Add($"dateTo={dateTo.Value:yyyy-MM-dd}");
            if (!string.IsNullOrWhiteSpace(search)) qs.Add($"search={Uri.EscapeDataString(search.Trim())}");

            vm.Result = await GetJsonAsync<PagedResultDto<BookingDto>>(client, "api/bookings/my?" + string.Join("&", qs))
                        ?? new PagedResultDto<BookingDto>(new List<BookingDto>(), page, PageSize, 0);

            var upcoming = await GetJsonAsync<PagedResultDto<BookingDto>>(
                client, "api/bookings/my?upcomingOnly=true&status=AwaitingPayment&sortAscending=true&page=1&pageSize=20");
            vm.AwaitingPayment = (upcoming?.Items ?? new List<BookingDto>())
                .Where(b => BookingDisplay.IsAwaitingPayment(b, DateTime.UtcNow))
                .OrderBy(b => b.PaymentDueAt)
                .FirstOrDefault();
            if (vm.AwaitingPayment != null)
                vm.AwaitingSeconds = BookingDisplay.SecondsLeft(vm.AwaitingPayment, DateTime.UtcNow);

            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelBooking(long id, string? returnUrl)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            HttpResponseMessage response;
            try
            {
                response = await client.DeleteAsync($"api/bookings/{id}");
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                TempData["Error"] = ServerUnavailableMessage;
                return RedirectBack(returnUrl);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Login", "Account");

            if (response.IsSuccessStatusCode)
                TempData["Success"] = "Bron ləğv edildi.";
            else
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Bron ləğv edilə bilmədi.";

            return RedirectBack(returnUrl);
        }

        private IActionResult RedirectBack(string? returnUrl) =>
            !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? LocalRedirect(returnUrl)
                : RedirectToAction(nameof(Bookings));


        [HttpGet]
        public async Task<IActionResult> Subscriptions()
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var (user, failure) = await LoadUserAsync(client);
            if (failure != null) return failure;

            var vm = new ProfileSubscriptionsVM { FullRefundHours = FullRefundHours, NowBaku = BakuTime.Now };
            vm.FillHeader(user!.Name, user.Surname, user.Email, user.Company, "subscriptions");

            var result = await GetJsonAsync<PagedResultDto<BookingDto>>(
                client, "api/bookings/my?search=" + Uri.EscapeDataString(BookingDisplay.CoworkingTitlePrefix) + "&page=1&pageSize=100");

            var subs = (result?.Items ?? new List<BookingDto>())
                .Where(BookingDisplay.IsCoworkingSubscription)
                .OrderByDescending(b => b.StartTime)
                .ToList();

            foreach (var b in subs)
            {
                var item = new SubscriptionItemVM
                {
                    Booking = b,
                    Months = (b.EndTime.Year - b.StartTime.Year) * 12 + b.EndTime.Month - b.StartTime.Month,
                };

                var paid = (b.PaymentStatus ?? BookingPaymentStatus.NotRequired) == BookingPaymentStatus.Paid;
                var running = b.StartTime <= vm.NowBaku && b.EndTime > vm.NowBaku;

                item.State = b.Status switch
                {
                    BookingStatus.Confirmed when b.FrozenAt != null => "frozen",
                    BookingStatus.Pending => "pending",
                    BookingStatus.AwaitingPayment => "awaiting",
                    BookingStatus.Confirmed when b.EndTime <= vm.NowBaku => "ended",
                    BookingStatus.Confirmed when running => "active",
                    BookingStatus.Confirmed => "upcoming",
                    _ => "closed",
                };

                if (b.Status == BookingStatus.Confirmed && paid && b.FrozenAt == null && b.EndTime > vm.NowBaku)
                {
                    var qr = await GetJsonAsync<CoworkingQrDto>(client, $"api/coworking/subscriptions/{b.Id}/qr");
                    item.QrToken = qr?.Token;
                }

                item.CanFreeze = item.State == "active" && b.EndTime.Date > vm.NowBaku.Date && b.FreezeCount < MaxFreezes;
                item.CanRenew = item.State == "ended" || (item.State == "active" && b.EndTime - vm.NowBaku <= TimeSpan.FromDays(14));
                item.RenewStart = b.EndTime.Date > vm.NowBaku.Date ? b.EndTime.Date : vm.NowBaku.Date;

                vm.Items.Add(item);
            }

            if (vm.Items.Any(i => i.State is "upcoming" or "awaiting" or "pending"))
                foreach (var i in vm.Items) i.CanRenew = false;

            vm.AwaitingPayment = subs
                .Where(b => BookingDisplay.IsAwaitingPayment(b, DateTime.UtcNow))
                .OrderBy(b => b.PaymentDueAt)
                .FirstOrDefault();
            if (vm.AwaitingPayment != null)
                vm.AwaitingSeconds = BookingDisplay.SecondsLeft(vm.AwaitingPayment, DateTime.UtcNow);

            return View(vm);
        }

        private const int MaxFreezes = 2;

        [HttpPost, ValidateAntiForgeryToken]
        public Task<IActionResult> FreezeSubscription(long id) =>
            SubscriptionActionAsync(id, "freeze", "Abunəlik donduruldu. Qalan günlər saxlanılır, yer digər istifadəçilər üçün açıldı.", "Abunəlik dondurula bilmədi.");

        [HttpPost, ValidateAntiForgeryToken]
        public Task<IActionResult> UnfreezeSubscription(long id) =>
            SubscriptionActionAsync(id, "unfreeze", "Abunəlik yenidən aktivdir. Yeni ödəniş tələb olunmur.", "Abunəlik aktiv edilə bilmədi.");

        private async Task<IActionResult> SubscriptionActionAsync(long id, string action, string successText, string failText)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            HttpResponseMessage response;
            try
            {
                response = await client.PostAsync($"api/coworking/subscriptions/{id}/{action}", null);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                TempData["Error"] = ServerUnavailableMessage;
                return RedirectToAction(nameof(Subscriptions));
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Login", "Account");

            if (response.IsSuccessStatusCode)
                TempData["Success"] = successText;
            else
                TempData["Error"] = await TryReadErrorAsync(response) ?? failText;

            return RedirectToAction(nameof(Subscriptions));
        }


        [HttpGet]
        public async Task<IActionResult> Notifications(int page = 1, bool unreadOnly = false)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var (user, failure) = await LoadUserAsync(client);
            if (failure != null) return failure;

            if (page < 1) page = 1;

            var vm = new ProfileNotificationsVM { UnreadOnly = unreadOnly };
            vm.FillHeader(user!.Name, user.Surname, user.Email, user.Company, "notifications");

            vm.Result = await GetJsonAsync<NotificationPageDto>(client,
                            $"api/notifications?page={page}&pageSize=15&unreadOnly={unreadOnly.ToString().ToLowerInvariant()}")
                        ?? new NotificationPageDto(new List<NotificationDto>(), page, 15, 0, 0);

            return View(vm);
        }


        [HttpGet]
        public async Task<IActionResult> Payments(PaymentState? status, DateTime? dateFrom, DateTime? dateTo, int page = 1)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var (user, failure) = await LoadUserAsync(client);
            if (failure != null) return failure;

            if (page < 1) page = 1;

            var vm = new ProfilePaymentsVM { Status = status, DateFrom = dateFrom, DateTo = dateTo };
            vm.FillHeader(user!.Name, user.Surname, user.Email, user.Company, "payments");

            var qs = new List<string> { $"page={page}", $"pageSize={PageSize}" };
            if (status.HasValue) qs.Add($"status={status.Value}");
            if (dateFrom.HasValue) qs.Add($"dateFrom={dateFrom.Value:yyyy-MM-dd}");
            if (dateTo.HasValue) qs.Add($"dateTo={dateTo.Value:yyyy-MM-dd}");

            vm.Result = await GetJsonAsync<MyPaymentsDto>(client, "api/payments/my?" + string.Join("&", qs))
                        ?? new MyPaymentsDto(new List<PaymentListItemDto>(), page, PageSize, 0, 0, 0);

            return View(vm);
        }


        [HttpGet]
        public async Task<IActionResult> Account()
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var (user, failure) = await LoadUserAsync(client);
            if (failure != null) return failure;

            var vm = new ProfileEditVM { Name = user!.Name, Surname = user.Surname, Company = user.Company };
            vm.FillHeader(user.Name, user.Surname, user.Email, user.Company, "account");
            return View(vm);
        }

        [HttpPost, ActionName("Account")]
        public async Task<IActionResult> AccountPost(ProfileEditVM model)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var (user, failure) = await LoadUserAsync(client);
            if (failure != null) return failure;

            model.FillHeader(user!.Name, user.Surname, user.Email, user.Company, "account");

            if (!ModelState.IsValid) return View(model);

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
            return RedirectToAction(nameof(Account));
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
            return RedirectToAction(nameof(Account));
        }


        private async Task<(UserDto? User, IActionResult? Failure)> LoadUserAsync(HttpClient client)
        {
            HttpResponseMessage response;
            try
            {
                response = await client.GetAsync("api/accounts/me");
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                TempData["Error"] = ServerUnavailableMessage;
                return (null, RedirectToAction("Index", "Home"));
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return (null, RedirectToAction("Login", "Account"));

            var user = response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<UserDto>(JsonOptions)
                : null;

            if (user == null)
            {
                TempData["Error"] = "Profil məlumatları yüklənmədi.";
                return (null, RedirectToAction("Index", "Home"));
            }

            return (user, null);
        }

        private static async Task<T?> GetJsonAsync<T>(HttpClient client, string url) where T : class
        {
            try
            {
                var response = await client.GetAsync(url);
                if (!response.IsSuccessStatusCode) return null;
                return await response.Content.ReadFromJsonAsync<T>(JsonOptions);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or NotSupportedException)
            {
                return null;
            }
        }

        private static async Task<string?> TryReadErrorAsync(HttpResponseMessage response)
        {
            try
            {
                var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);
                return error?.Error;
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
                return null;
            }
        }
    }
}
