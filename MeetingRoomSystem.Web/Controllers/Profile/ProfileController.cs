using System.Globalization;
using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities;
using MeetingRoomSystem.Web.Utilities.Enums;
using MeetingRoomSystem.Web.Utilities.Extensions;
using MeetingRoomSystem.Web.Utilities.RateLimiting;
using MeetingRoomSystem.Web.ViewModels.Profiles;
using MeetingRoomSystem.Web.ViewModels.Rooms;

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

            // Təsdiqlənmiş və ödənişi tamamlanmış (və ya ödəniş tələb olunmayan) bronlar; coworking abunəliyi bura aid deyil.
            var settled = active
                .Where(b => b.Status == BookingStatus.Confirmed
                         && ((b.PaymentStatus ?? BookingPaymentStatus.NotRequired) == BookingPaymentStatus.Paid
                             || (b.PaymentStatus ?? BookingPaymentStatus.NotRequired) == BookingPaymentStatus.NotRequired)
                         && !BookingDisplay.IsCoworkingSubscription(b))
                .ToList();

            // Gələcək/yaxınlaşan: hələ başlamayanlar, başlama tarixi bugünə ən yaxın olandan başlayaraq (saatlıq və aylıq, ofis daxil).
            var future = settled.Where(b => b.StartTime > vm.NowBaku).OrderBy(b => b.StartTime).ToList();
            vm.UpcomingCount = future.Count;
            vm.Upcoming = future.Take(5).ToList();

            // «Hazırda aktiv»: bu gün bronun tarix aralığına düşən təsdiqlənmiş və ödənilmiş bronlar
            // (davam edən saatlıq bron, aylıq ofis və coworking abunəliyi; dondurulmuş abunəlik daxil deyil).
            vm.Ongoing = active
                .Where(b => b.Status == BookingStatus.Confirmed
                         && ((b.PaymentStatus ?? BookingPaymentStatus.NotRequired) == BookingPaymentStatus.Paid
                             || (b.PaymentStatus ?? BookingPaymentStatus.NotRequired) == BookingPaymentStatus.NotRequired)
                         && b.FrozenAt == null
                         && b.StartTime <= vm.NowBaku && b.EndTime > vm.NowBaku)
                .OrderBy(b => b.EndTime)
                .ToList();

            // «Növbəti bron»: ofis və coworking istisna olmaqla, başlama tarixi ən yaxın olan.
            var rooms = await GetJsonAsync<PagedResultDto<RoomDto>>(client, "api/rooms?page=1&pageSize=1000");
            var roomTypes = (rooms?.Items ?? new List<RoomDto>()).ToDictionary(r => r.Id, r => r.Type);
            bool IsOffice(BookingDto b) => roomTypes.TryGetValue(b.RoomId, out var type)
                ? type == RoomType.Office
                : b.Type == BookingType.Monthly;
            vm.NextBooking = future.FirstOrDefault(b => !IsOffice(b));

            // Ödəniş gözləyənlər: həm gözləyən bronlar, həm də təsdiqlənmiş bronun uzatma/dəyişiklik fərqi (əlavə ödəniş).
            var utcNowIdx = DateTime.UtcNow;
            vm.AwaitingCount = active.Count(b => BookingDisplay.IsAwaitingPayment(b, utcNowIdx)
                                              || BookingDisplay.IsChangeAwaitingPayment(b, utcNowIdx));

            var awaitingPick = PickAwaiting(active, utcNowIdx);
            vm.AwaitingPayment = awaitingPick.Booking;
            vm.AwaitingIsTopUp = awaitingPick.IsTopUp;
            vm.AwaitingAmount = awaitingPick.Amount;
            vm.AwaitingSeconds = awaitingPick.Seconds;

            var monthStart = new DateTime(vm.NowBaku.Year, vm.NowBaku.Month, 1);
            var month = await GetJsonAsync<MyPaymentsDto>(
                client, $"api/payments/my?status=Paid&dateFrom={monthStart:yyyy-MM-dd}&page=1&pageSize=1");
            vm.PaidThisMonth = month?.TotalPaid ?? 0m;
            vm.PaidThisMonthCount = month?.TotalCount ?? 0;

            var recent = await GetJsonAsync<MyPaymentsDto>(client, "api/payments/my?page=1&pageSize=5");
            vm.RecentPayments = recent?.Items ?? new List<PaymentListItemDto>();

            return View(vm);
        }


        /// <summary>
        /// Ən yaxın vaxtda bitən ödənişi seçir: ya ödəniş gözləyən bron, ya da təsdiqlənmiş bronun əlavə ödənişi (uzatma/dəyişiklik/plan yüksəltmə fərqi).
        /// </summary>
        private static (BookingDto? Booking, bool IsTopUp, decimal Amount, int Seconds) PickAwaiting(
            IEnumerable<BookingDto> items, DateTime utcNow)
        {
            BookingDto? best = null;
            var topUp = false;
            var amount = 0m;
            var seconds = int.MaxValue;

            foreach (var b in items)
            {
                if (BookingDisplay.IsAwaitingPayment(b, utcNow))
                {
                    var s = BookingDisplay.SecondsLeft(b, utcNow);
                    if (s < seconds)
                    {
                        best = b;
                        topUp = false;
                        amount = b.TotalPrice;
                        seconds = s;
                    }
                }
                else if (BookingDisplay.IsChangeAwaitingPayment(b, utcNow) && b.PendingChange is { } c && c.DueAt.HasValue)
                {
                    var due = DateTime.SpecifyKind(c.DueAt.Value, DateTimeKind.Utc);
                    var s = (int)Math.Max(0, (due - utcNow).TotalSeconds);
                    if (s < seconds)
                    {
                        best = b;
                        topUp = true;
                        amount = c.Difference;
                        seconds = s;
                    }
                }
            }

            return (best, topUp, amount, best == null ? 0 : seconds);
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
            var confirmedUpcoming = await GetJsonAsync<PagedResultDto<BookingDto>>(
                client, "api/bookings/my?status=Confirmed&upcomingOnly=true&page=1&pageSize=100");
            var awaitingPick = PickAwaiting(
                (upcoming?.Items ?? new List<BookingDto>()).Concat(confirmedUpcoming?.Items ?? new List<BookingDto>()),
                DateTime.UtcNow);
            vm.AwaitingPayment = awaitingPick.Booking;
            vm.AwaitingIsTopUp = awaitingPick.IsTopUp;
            vm.AwaitingAmount = awaitingPick.Amount;
            vm.AwaitingSeconds = awaitingPick.Seconds;

            return View(vm);
        }

        /// <summary>Bron detalları pəncərəsi üçün HTML hissəsi (iştirakçılar daxil).</summary>
        [HttpGet]
        public async Task<IActionResult> BookingDetails(long id)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var booking = await GetJsonAsync<BookingDto>(client, $"api/bookings/{id}");
            if (booking == null) return NotFound();

            var room = await GetJsonAsync<PublicRoomDto>(client, $"api/public/rooms/{booking.RoomId}");

            return PartialView("_BookingDetails", new ProfileBookingDetailsVM
            {
                Booking = booking,
                Room = room,
                NowBaku = BakuTime.Now,
            });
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
        public async Task<IActionResult> Calendar()
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var (user, failure) = await LoadUserAsync(client);
            if (failure != null) return failure;

            var vm = new ProfileCalendarVM { FullRefundHours = FullRefundHours, NowBaku = BakuTime.Now };
            vm.FillHeader(user!.Name, user.Surname, user.Email, user.Company, "calendar");
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> CalendarEvents(DateTime start, DateTime end, bool includeClosed = false)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var all = new List<BookingDto>();

            for (var page = 1; page <= CalendarMaxPages; page++)
            {
                var url = $"api/bookings/my?dateFrom={start:yyyy-MM-dd}&dateTo={end:yyyy-MM-dd}" +
                          $"&sortAscending=true&page={page}&pageSize=100";

                HttpResponseMessage response;
                try
                {
                    response = await client.GetAsync(url);
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
                {
                    return StatusCode(503, new { error = ServerUnavailableMessage });
                }

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    return StatusCode(401, new { error = "Sessiya başa çatıb. Yenidən daxil olun." });

                if (!response.IsSuccessStatusCode)
                    return StatusCode((int)response.StatusCode, new { error = "Bronlar yüklənmədi." });

                var result = await response.Content.ReadFromJsonAsync<PagedResultDto<BookingDto>>(JsonOptions);
                if (result == null || result.Items.Count == 0)
                    break;

                all.AddRange(result.Items);
                if (all.Count >= result.TotalCount)
                    break;
            }

            if (!includeClosed)
                all = all.Where(b => b.Status is BookingStatus.Confirmed or BookingStatus.Pending or BookingStatus.AwaitingPayment).ToList();

            var nowBaku = BakuTime.Now;
            var utcNow = DateTime.UtcNow;
            var calendarUrl = Url.Action(nameof(Calendar), "Profile") ?? "/Profile/Calendar";

            var events = all.Select(b =>
            {
                var closed = b.Status is BookingStatus.Cancelled or BookingStatus.Rejected or BookingStatus.PaymentExpired;
                var waiting = b.Status is BookingStatus.Pending or BookingStatus.AwaitingPayment;
                var coworking = BookingDisplay.IsCoworkingSubscription(b);
                var past = b.EndTime < nowBaku;
                var pay = b.PaymentStatus ?? BookingPaymentStatus.NotRequired;
                var change = b.Status == BookingStatus.Confirmed ? b.PendingChange : null;

                var color = closed ? "#b8ad98"
                          : coworking ? "#0f766e"
                          : b.Status == BookingStatus.Pending ? "#d9a521"
                          : b.Status == BookingStatus.AwaitingPayment ? "#2b6a99"
                          : "#2f6b3a";

                var classes = new List<string>();
                if (closed) classes.Add("cal-ev-closed");
                if (waiting) classes.Add("cal-ev-waiting");
                if (past && !closed) classes.Add("cal-ev-past");

                string? changeText = null;
                if (change != null)
                {
                    changeText = (change.Status == BookingChangeStatus.AwaitingPayment
                                     ? "Dəyişiklik təsdiqləndi, əlavə ödəniş gözlənilir"
                                     : "Dəyişiklik sorğusu admin təsdiqini gözləyir")
                                 + $": {change.RoomName}, {BookingDisplay.ChangeWhen(change, b.Type)} "
                                 + $"({(change.Difference > 0 ? "+" : "")}{change.Difference:0.##} ₼)";
                }

                var canCancel = !coworking && BookingDisplay.CanCancel(b, nowBaku);

                return new
                {
                    id = b.Id.ToString(),
                    title = coworking ? b.Title : $"{b.RoomName}: {b.Title}",
                    start = b.StartTime,
                    end = b.EndTime,
                    allDay = b.Type == BookingType.Monthly,
                    backgroundColor = color,
                    borderColor = color,
                    textColor = b.Status == BookingStatus.Pending ? "#2b1a0e" : "#ffffff",
                    classNames = classes.ToArray(),
                    extendedProps = new
                    {
                        roomName = b.RoomName,
                        bookingTitle = b.Title,
                        status = b.Status.ToString(),
                        statusLabel = b.Status.Label(),
                        statusCss = BookingDisplay.StatusCss(b.Status),
                        when = BookingDisplay.When(b),
                        typeLabel = coworking ? "Coworking abunəliyi" : b.Type == BookingType.Hourly ? "Saatlıq" : "Aylıq",
                        price = b.TotalPrice.ToString("0.##"),
                        participants = b.Participants?.Count ?? 0,
                        note = b.Note,
                        reason = closed ? b.RejectionReason : null,
                        paymentLabel = pay != BookingPaymentStatus.NotRequired ? pay.Label() : null,
                        changeText,
                        isCoworking = coworking,
                        isClosed = closed,
                        isPast = past,
                        canPay = BookingDisplay.IsAwaitingPayment(b, utcNow),
                        canPayChange = BookingDisplay.IsChangeAwaitingPayment(b, utcNow),
                        canWithdraw = change != null,
                        canEdit = BookingDisplay.CanEdit(b, nowBaku),
                        canExtend = BookingDisplay.CanExtend(b, nowBaku),
                        canCancel,
                        canRebook = !coworking && (closed || (b.Status == BookingStatus.Confirmed && past)),
                        cancelConfirm = canCancel ? BookingDisplay.CancelConfirm(b, nowBaku, FullRefundHours) : null,
                        checkoutUrl = Url.Action("Checkout", "Payment", new { id = b.Id }),
                        editUrl = Url.Action("Edit", "Booking", new { id = b.Id }),
                        extendUrl = Url.Action("Extend", "Booking", new { id = b.Id }),
                        withdrawUrl = Url.Action("WithdrawChange", "Booking", new { id = b.Id }),
                        cancelUrl = Url.Action(nameof(CancelBooking), "Profile", new { id = b.Id }),
                        rebookUrl = Url.Action("Create", "Booking", new { roomId = b.RoomId }),
                        returnUrl = calendarUrl,
                        subscriptionsUrl = Url.Action(nameof(Subscriptions), "Profile")
                    }
                };
            }).ToList();

            return Json(events, CalendarJsonOptions);
        }

        private const int CalendarMaxPages = 20;

        private static readonly JsonSerializerOptions CalendarJsonOptions = new(JsonSerializerDefaults.Web);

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

                // Plan yüksəltmə: ödənilmiş, bitməmiş, dondurulmamış və gözləyən sorğusu olmayan abunəlik.
                if (b.Status == BookingStatus.Confirmed && paid && b.FrozenAt == null
                    && b.EndTime > vm.NowBaku && b.PendingChange == null)
                {
                    item.UpgradeOptions = RoomsIndexVM.CoworkingPlans
                        .Where(p => p.Months > item.Months && p.Price > b.TotalPrice)
                        .Select(p => new SubscriptionUpgradeOption(p.Months, p.Title, p.Price, p.Price - b.TotalPrice))
                        .ToList();
                }

                vm.Items.Add(item);
            }

            if (vm.Items.Any(i => i.State is "upcoming" or "awaiting" or "pending"))
                foreach (var i in vm.Items) i.CanRenew = false;

            var awaitingPick = PickAwaiting(subs, DateTime.UtcNow);
            vm.AwaitingPayment = awaitingPick.Booking;
            vm.AwaitingIsTopUp = awaitingPick.IsTopUp;
            vm.AwaitingAmount = awaitingPick.Amount;
            vm.AwaitingSeconds = awaitingPick.Seconds;

            return View(vm);
        }

        private const int MaxFreezes = 2;

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpgradeSubscription(long id, int months)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            HttpResponseMessage response;
            try
            {
                response = await client.PostAsJsonAsync($"api/coworking/subscriptions/{id}/upgrade", new { Months = months });
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                TempData["Error"] = ServerUnavailableMessage;
                return RedirectToAction(nameof(Subscriptions));
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Login", "Account");

            if (response.IsSuccessStatusCode)
                TempData["Success"] = "Plan yüksəltmə sorğunuz admin təsdiqinə göndərildi. Təsdiqdən sonra yalnız qiymət fərqini ödəyəcəksiniz; o vaxta qədər abunəliyiniz cari planla davam edir.";
            else
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Plan yüksəldilə bilmədi.";

            return RedirectToAction(nameof(Subscriptions));
        }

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

            // Ödəniş gözləyənlər filtrdən və səhifələmədən asılı deyil: onlar tarixçə yox, görüləcək işdir.
            var utcNow = DateTime.UtcNow;
            var holds = await GetJsonAsync<PagedResultDto<BookingDto>>(
                client, "api/bookings/my?status=AwaitingPayment&page=1&pageSize=50");
            foreach (var b in holds?.Items ?? new List<BookingDto>())
            {
                if (!BookingDisplay.IsAwaitingPayment(b, utcNow)) continue;
                vm.Awaiting.Add(new AwaitingPaymentItemVM
                {
                    Booking = b,
                    Amount = b.TotalPrice,
                    Seconds = BookingDisplay.SecondsLeft(b, utcNow),
                });
            }

            var confirmed = await GetJsonAsync<PagedResultDto<BookingDto>>(
                client, "api/bookings/my?status=Confirmed&upcomingOnly=true&page=1&pageSize=100");
            foreach (var b in confirmed?.Items ?? new List<BookingDto>())
            {
                if (!BookingDisplay.IsChangeAwaitingPayment(b, utcNow) || b.PendingChange?.DueAt == null) continue;
                var c = b.PendingChange;
                var due = DateTime.SpecifyKind(c.DueAt!.Value, DateTimeKind.Utc);
                vm.Awaiting.Add(new AwaitingPaymentItemVM
                {
                    Booking = b,
                    IsTopUp = true,
                    Amount = c.Difference,
                    Seconds = (int)Math.Max(0, (due - utcNow).TotalSeconds),
                });
            }

            vm.Awaiting = vm.Awaiting.OrderBy(a => a.Seconds).ToList();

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

        private const long MaxAvatarBytes = 5 * 1024 * 1024;

        private static readonly string[] AvatarContentTypes = { "image/jpeg", "image/png", "image/webp" };

        public record AvatarResult(string? AvatarUrl);

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadAvatar(IFormFile? avatar)
        {
            if (avatar == null || avatar.Length == 0)
            {
                TempData["Error"] = "Şəkil seçin.";
                return RedirectToAction(nameof(Account));
            }

            if (avatar.Length > MaxAvatarBytes)
            {
                TempData["Error"] = "Şəkil 5 MB-dan böyük ola bilməz.";
                return RedirectToAction(nameof(Account));
            }

            if (!AvatarContentTypes.Contains(avatar.ContentType, StringComparer.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Yalnız JPG, PNG və ya WebP şəkli yükləmək olar.";
                return RedirectToAction(nameof(Account));
            }

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            HttpResponseMessage response;
            try
            {
                response = await client.PutPhotoAsync("api/accounts/me/avatar", avatar);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                TempData["Error"] = ServerUnavailableMessage;
                return RedirectToAction(nameof(Account));
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Login", "Account");

            if (!response.IsSuccessStatusCode)
            {
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Şəkil yüklənmədi.";
                return RedirectToAction(nameof(Account));
            }

            AvatarResult? result = null;
            try
            {
                result = await response.Content.ReadFromJsonAsync<AvatarResult>(JsonOptions);
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
            }

            await SetAvatarClaimAsync(result?.AvatarUrl);
            TempData["Success"] = "Profil şəkli yeniləndi.";
            return RedirectToAction(nameof(Account));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveAvatar()
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            HttpResponseMessage response;
            try
            {
                response = await client.DeleteAsync("api/accounts/me/avatar");
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                TempData["Error"] = ServerUnavailableMessage;
                return RedirectToAction(nameof(Account));
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Login", "Account");

            if (!response.IsSuccessStatusCode)
            {
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Şəkil silinmədi.";
                return RedirectToAction(nameof(Account));
            }

            await SetAvatarClaimAsync(null);
            TempData["Success"] = "Profil şəkli silindi.";
            return RedirectToAction(nameof(Account));
        }

        // Cookie-dəki avatar claim-ini yeniləyir ki, başlıqda şəkil yenidən giriş etmədən dəyişsin.
        private async Task SetAvatarClaimAsync(string? url)
        {
            var auth = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            if (!auth.Succeeded || auth.Principal?.Identity is not ClaimsIdentity current || auth.Properties == null)
                return;

            var identity = new ClaimsIdentity(
                current.Claims.Where(c => c.Type != AccountController.AvatarClaim),
                current.AuthenticationType, current.NameClaimType, current.RoleClaimType);

            if (!string.IsNullOrWhiteSpace(url))
                identity.AddClaim(new Claim(AccountController.AvatarClaim, url));

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), auth.Properties);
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
