using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities;
using MeetingRoomSystem.Web.Utilities.Enums;
using MeetingRoomSystem.Web.Utilities.Extensions;
using MeetingRoomSystem.Web.ViewModels.Admin.Coworking;
using MeetingRoomSystem.Web.ViewModels.Admin.Rooms;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MeetingRoomSystem.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class CoworkingController : Controller
    {
        private const int RequiredPhotos = 4;
        private const int MaxPhotoSizeMb = 5;
        private const int CoworkingFlag = 1 << ((int)RoomType.Coworking - 1);

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly IHttpClientFactory _httpClientFactory;

        public CoworkingController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        private const int HoldDays = 7;
        private const int ForecastStepDays = 30;
        private const int MaxPages = 10;
        private static readonly int[] PlanMonths = { 1, 6, 12 };

        [HttpGet]
        public async Task<IActionResult> Index(string? filter, int? plan, DateTime? dateFrom, DateTime? dateTo, string? q)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var space = await GetSpaceAsync(client);
            var vm = await BuildAsync(client, space, filter, plan, dateFrom, dateTo, q);
            return View(vm);
        }

        /// <summary>CSV ixracı: cari filtrlərlə.</summary>
        [HttpGet]
        public async Task<IActionResult> Export(string? filter, int? plan, DateTime? dateFrom, DateTime? dateTo, string? q)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var space = await GetSpaceAsync(client);
            var vm = await BuildAsync(client, space, filter, plan, dateFrom, dateTo, q);

            var sb = new StringBuilder();
            sb.AppendLine("Abunəlik №;Abunəçi;Plan;Başlama;Bitmə;Məbləğ (AZN);Ödəniş;Status;Dondurma sayı;Qalan gün;Yaradılıb");
            foreach (var r in vm.Rows)
            {
                var b = r.Booking;
                var pay = (b.PaymentStatus ?? BookingPaymentStatus.NotRequired).Label();
                sb.AppendLine(string.Join(';', new[]
                {
                    Csv(b.Code ?? b.Id.ToString()),
                    Csv(b.OrganiserName),
                    Csv(b.Title.Replace(BookingDisplay.CoworkingTitlePrefix, "").TrimStart(' ', '·')),
                    b.StartTime.ToString("dd.MM.yyyy"),
                    b.EndTime.AddDays(-1).ToString("dd.MM.yyyy"),
                    b.TotalPrice.ToString("0.##"),
                    Csv(pay),
                    Csv(StateText(r.State)),
                    b.FreezeCount.ToString(),
                    r.State is "active" or "expiring" or "frozen" ? r.DaysLeft.ToString() : "",
                    b.CreatedAt?.ToString("dd.MM.yyyy HH:mm") ?? "",
                }));
            }

            var bytes = new UTF8Encoding(true).GetBytes(sb.ToString());
            var name = $"coworking-abunelikler-{BookingDisplay.UtcToBaku(DateTime.UtcNow):yyyyMMdd-HHmm}.csv";
            return File(bytes, "text/csv; charset=utf-8", name);
        }

        private static string Csv(string? value)
        {
            var v = (value ?? string.Empty).Replace("\"", "\"\"");
            // Excel formula inyeksiyasının qarşısı
            if (v.Length > 0 && (v[0] is '=' or '+' or '-' or '@')) v = "'" + v;
            return $"\"{v}\"";
        }

        public static string StateText(string state) => state switch
        {
            "active" => "Aktiv",
            "expiring" => "Tezliklə bitir",
            "upcoming" => "Başlayacaq",
            "frozen" => "Dondurulub",
            "pending" => "Təsdiq gözləyir",
            "awaiting" => "Ödəniş gözləyir",
            "ended" => "Bitib",
            "cancelled" => "Ləğv edilib",
            "rejected" => "Rədd edilib",
            "expired" => "Ödəniş vaxtı bitib",
            _ => "Bağlı",
        };

        private static string StateOf(BookingDto b, DateTime now)
        {
            if (b.Status == BookingStatus.Confirmed)
            {
                if (b.FrozenAt != null) return "frozen";
                if (b.EndTime <= now) return "ended";
                if (b.StartTime > now) return "upcoming";
                return (b.EndTime - now).TotalDays <= HoldDays ? "expiring" : "active";
            }

            return b.Status switch
            {
                BookingStatus.Pending => "pending",
                BookingStatus.AwaitingPayment => "awaiting",
                BookingStatus.Cancelled => "cancelled",
                BookingStatus.Rejected => "rejected",
                BookingStatus.PaymentExpired => "expired",
                _ => "closed",
            };
        }

        private static bool Holds(BookingDto b) =>
            b.Status is BookingStatus.Confirmed or BookingStatus.AwaitingPayment && b.FrozenAt == null;

        private static int MonthsOf(BookingDto b) =>
            (b.EndTime.Year - b.StartTime.Year) * 12 + b.EndTime.Month - b.StartTime.Month;

        private async Task<CoworkingIndexVM> BuildAsync(
            HttpClient client, RoomDto? space, string? filter, int? plan, DateTime? dateFrom, DateTime? dateTo, string? q)
        {
            var vm = new CoworkingIndexVM
            {
                Space = space,
                Filter = string.IsNullOrWhiteSpace(filter) ? "all" : filter,
                Plan = plan is 1 or 6 or 12 ? plan : null,
                DateFrom = dateFrom?.Date,
                DateTo = dateTo?.Date,
                Q = string.IsNullOrWhiteSpace(q) ? null : q.Trim(),
            };

            if (space == null) return vm;

            // Bütün abunəliklər (100-lük səhifələrlə)
            var all = new List<BookingDto>();
            for (var page = 1; page <= MaxPages; page++)
            {
                var response = await client.GetAsync(
                    $"api/bookings?roomId={space.Id}&search={Uri.EscapeDataString(BookingDisplay.CoworkingTitlePrefix)}&page={page}&pageSize=100");
                if (!response.IsSuccessStatusCode) break;

                var paged = await response.Content.ReadFromJsonAsync<PagedResultDto<BookingDto>>(JsonOptions);
                if (paged == null || paged.Items.Count == 0) break;

                all.AddRange(paged.Items);
                if (all.Count >= paged.TotalCount) break;
            }
            all = all.Where(BookingDisplay.IsCoworkingSubscription).ToList();

            var now = BookingDisplay.UtcToBaku(DateTime.UtcNow);
            var today = now.Date;

            // Sayğaclar (bütün abunəliklər üzrə)
            var states = all.ToDictionary(b => b.Id, b => StateOf(b, now));
            vm.TotalCount = all.Count;
            vm.ActiveCount = states.Values.Count(s => s is "active" or "expiring");
            vm.ExpiringCount = states.Values.Count(s => s == "expiring");
            vm.UpcomingCount = states.Values.Count(s => s == "upcoming");
            vm.FrozenCount = states.Values.Count(s => s == "frozen");
            vm.PendingCount = states.Values.Count(s => s == "pending");
            vm.AwaitingPaymentCount = states.Values.Count(s => s == "awaiting");
            vm.EndedCount = states.Values.Count(s => s == "ended");
            vm.CancelledCount = states.Values.Count(s => s == "cancelled");
            vm.RejectedCount = states.Values.Count(s => s == "rejected");
            vm.PaymentExpiredCount = states.Values.Count(s => s == "expired");

            vm.Filters = new List<CoworkingFilterVM>
            {
                new("all", "Hamısı", vm.TotalCount),
                new("active", "Aktiv", vm.ActiveCount),
                new("expiring", $"Tezliklə bitir ({HoldDays} gün)", vm.ExpiringCount),
                new("upcoming", "Başlayacaq", vm.UpcomingCount),
                new("frozen", "Dondurulub", vm.FrozenCount),
                new("pending", "Təsdiq gözləyir", vm.PendingCount),
                new("awaiting", "Ödəniş gözləyir", vm.AwaitingPaymentCount),
                new("ended", "Bitib", vm.EndedCount),
                new("cancelled", "Ləğv edilib", vm.CancelledCount),
                new("rejected", "Rədd edilib", vm.RejectedCount),
                new("expired", "Ödəniş vaxtı bitib", vm.PaymentExpiredCount),
            };

            // Doluluq (dondurulmuşlar yer tutmur)
            int OccupiedAt(DateTime d) => all.Count(b => Holds(b) && b.StartTime <= d && b.EndTime > d);
            vm.OccupiedToday = OccupiedAt(now);
            vm.Forecast = new List<OccupancyPointVM>
            {
                new("Bu gün", vm.OccupiedToday),
                new(today.AddDays(ForecastStepDays).ToString("dd.MM.yyyy"), OccupiedAt(today.AddDays(ForecastStepDays))),
                new(today.AddDays(ForecastStepDays * 2).ToString("dd.MM.yyyy"), OccupiedAt(today.AddDays(ForecastStepDays * 2))),
            };

            // Filtr + əlavə filtrlər
            IEnumerable<BookingDto> list = vm.Filter switch
            {
                "active" => all.Where(b => states[b.Id] is "active" or "expiring"),
                "expiring" => all.Where(b => states[b.Id] == "expiring"),
                "upcoming" => all.Where(b => states[b.Id] == "upcoming"),
                "frozen" => all.Where(b => states[b.Id] == "frozen"),
                "pending" => all.Where(b => states[b.Id] == "pending"),
                "awaiting" => all.Where(b => states[b.Id] == "awaiting"),
                "ended" => all.Where(b => states[b.Id] == "ended"),
                "cancelled" => all.Where(b => states[b.Id] == "cancelled"),
                "rejected" => all.Where(b => states[b.Id] == "rejected"),
                "expired" => all.Where(b => states[b.Id] == "expired"),
                _ => all,
            };

            if (vm.Plan.HasValue)
                list = list.Where(b => MonthsOf(b) == vm.Plan.Value);

            if (vm.DateFrom.HasValue)
                list = list.Where(b => b.EndTime.Date > vm.DateFrom.Value);
            if (vm.DateTo.HasValue)
                list = list.Where(b => b.StartTime.Date <= vm.DateTo.Value);

            if (vm.Q != null)
            {
                var ids = new HashSet<string>();
                var userResponse = await client.GetAsync($"api/accounts?search={Uri.EscapeDataString(vm.Q)}&pageSize=100");
                if (userResponse.IsSuccessStatusCode)
                {
                    var users = await userResponse.Content.ReadFromJsonAsync<PagedResultDto<UserDto>>(JsonOptions);
                    foreach (var u in users?.Items ?? new List<UserDto>()) ids.Add(u.Id);
                }

                list = list.Where(b =>
                    ids.Contains(b.OrganiserId) ||
                    b.OrganiserName.Contains(vm.Q, StringComparison.OrdinalIgnoreCase) ||
                    (b.Code != null && b.Code.Contains(vm.Q, StringComparison.OrdinalIgnoreCase)));
            }

            foreach (var b in list.OrderByDescending(b => b.StartTime).ThenByDescending(b => b.Id))
            {
                var state = states[b.Id];
                var paid = (b.PaymentStatus ?? BookingPaymentStatus.NotRequired) == BookingPaymentStatus.Paid;
                var running = state is "active" or "expiring";
                var startAt = b.StartTime > now ? b.StartTime : now;

                vm.Rows.Add(new CoworkingRowVM
                {
                    Booking = b,
                    State = state,
                    Months = MonthsOf(b),
                    CanApprove = state == "pending",
                    SpaceFullForApprove = state == "pending" && OccupiedAt(startAt) >= space.Capacity,
                    CanFreeze = running && paid && b.EndTime.Date > today,
                    CanUnfreeze = state == "frozen",
                    CanRenew = state is "ended" or "active" or "expiring" or "upcoming" or "frozen" && b.Status == BookingStatus.Confirmed,
                    CanCancel = state is "pending" or "awaiting" or "upcoming" or "active" or "expiring" or "frozen",
                    HasQr = (running || state == "upcoming") && paid,
                    RenewStart = b.EndTime.Date > today ? b.EndTime.Date : today,
                    DaysLeft = state == "frozen" ? (b.FrozenRemainingDays ?? 0) : Math.Max(0, (b.EndTime.Date - today).Days),
                });
            }

            vm.Stats = BuildStats(all, states, now);
            return vm;
        }

        private static CoworkingStatsVM BuildStats(List<BookingDto> all, Dictionary<long, string> states, DateTime now)
        {
            // Gəlir qaydası: təsdiqlənmiş + itirilmiş (geri qaytarılmayan) ləğvlər
            bool Revenue(BookingDto b) =>
                b.Status == BookingStatus.Confirmed ||
                (b.Status == BookingStatus.Cancelled && b.PaymentStatus == BookingPaymentStatus.Forfeited);

            var stats = new CoworkingStatsVM();
            var paidSubs = all.Where(Revenue).ToList();
            stats.TotalRevenue = paidSubs.Sum(b => b.TotalPrice);

            // Son 6 ay: yeni abunəliklər və gəlir (yaranma tarixinə görə)
            var firstOfThisMonth = new DateTime(now.Year, now.Month, 1);
            for (var i = 5; i >= 0; i--)
            {
                var from = firstOfThisMonth.AddMonths(-i);
                var to = from.AddMonths(1);
                var inMonth = paidSubs.Where(b => (b.CreatedAt ?? b.StartTime) >= from && (b.CreatedAt ?? b.StartTime) < to).ToList();
                stats.Months.Add(new MonthStatVM(from.ToString("MM.yyyy"), inMonth.Count, inMonth.Sum(b => b.TotalPrice)));
            }

            foreach (var m in PlanMonths)
            {
                var rows = paidSubs.Where(b => MonthsOf(b) == m).ToList();
                stats.Plans.Add(new PlanStatVM(m, $"{m} ay", rows.Count, rows.Sum(b => b.TotalPrice)));
            }

            // Yenilənmə faizi: bitmiş abunəliklərdən neçəsinin ardınca (bitmədən əvvəl və ya 14 gün ərzində) eyni müştəri yeni abunəlik alıb
            var live = all.Where(b => b.Status is BookingStatus.Confirmed or BookingStatus.AwaitingPayment or BookingStatus.Pending).ToList();
            var ended = all.Where(b => states[b.Id] == "ended").ToList();
            stats.RenewalEligible = ended.Count;
            stats.RenewalRenewed = ended.Count(e => live.Any(n =>
                n.Id != e.Id &&
                n.OrganiserId == e.OrganiserId &&
                n.StartTime >= e.StartTime.AddDays(1) &&
                n.StartTime.Date <= e.EndTime.Date.AddDays(14) &&
                n.EndTime > e.EndTime));

            return stats;
        }

        // ---------- Əməliyyatlar ----------

        [HttpPost]
        public Task<IActionResult> Approve(long id, string? returnUrl) =>
            PostAsync($"api/bookings/{id}/approve", null, "Abunəlik təsdiqləndi. Müştəriyə ödəniş üçün 15 dəqiqə verildi.", "Abunəlik təsdiqlənə bilmədi.", returnUrl);

        [HttpPost]
        public Task<IActionResult> Reject(long id, string? reason, string? returnUrl)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "Rədd səbəbi tələb olunur.";
                return Task.FromResult(Back(returnUrl));
            }

            return PostAsync($"api/bookings/{id}/reject", new { Reason = reason.Trim() }, "Abunəlik rədd edildi.", "Abunəlik rədd edilə bilmədi.", returnUrl);
        }

        [HttpPost]
        public Task<IActionResult> Freeze(long id, string? returnUrl) =>
            PostAsync($"api/coworking/subscriptions/{id}/freeze", null, "Abunəlik donduruldu, yer sərbəst oldu.", "Abunəlik dondurula bilmədi.", returnUrl);

        [HttpPost]
        public Task<IActionResult> Unfreeze(long id, string? returnUrl) =>
            PostAsync($"api/coworking/subscriptions/{id}/unfreeze", null, "Abunəlik yenidən aktivdir.", "Abunəlik aktiv edilə bilmədi.", returnUrl);

        [HttpPost]
        public Task<IActionResult> ResendQr(long id, string? returnUrl) =>
            PostAsync($"api/coworking/subscriptions/{id}/resend-qr", null, "QR kod müştərinin email ünvanına yenidən göndərildi.", "QR kod göndərilə bilmədi.", returnUrl);

        [HttpPost]
        public async Task<IActionResult> CreateSubscription(string? userId, int months, DateTime? startDate, string? paymentMethod, string? returnUrl)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var space = await GetSpaceAsync(client);
            if (space == null)
            {
                TempData["Error"] = "Coworking məkanı hələ yaradılmayıb.";
                return RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrWhiteSpace(userId) || startDate == null || string.IsNullOrWhiteSpace(paymentMethod))
            {
                TempData["Error"] = "Müştərini, başlama tarixini və ödəniş üsulunu seçin.";
                return Back(returnUrl);
            }

            return await PostAsync("api/coworking/admin/subscribe",
                new { RoomId = space.Id, UserId = userId, Months = months, StartDate = startDate.Value.Date, PaymentMethod = paymentMethod },
                "Abunəlik yaradıldı, QR kod müştəriyə email ilə göndərildi.", "Abunəlik yaradıla bilmədi.", returnUrl);
        }

        /// <summary>Abunəlik yaratma pəncərəsində müştəri axtarışı (ad və ya email).</summary>
        [HttpGet]
        public async Task<IActionResult> Users(string? q)
        {
            if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 2)
                return Json(Array.Empty<object>());

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.GetAsync($"api/accounts?search={Uri.EscapeDataString(q.Trim())}&pageSize=10");
            if (!response.IsSuccessStatusCode)
                return Json(Array.Empty<object>());

            var users = await response.Content.ReadFromJsonAsync<PagedResultDto<UserDto>>(JsonOptions);
            return Json((users?.Items ?? new List<UserDto>())
                .Where(u => !u.IsBlocked)
                .Select(u => new { id = u.Id, text = $"{u.Name} {u.Surname}".Trim() + " · " + u.Email }));
        }

        /// <summary>QR detalı pəncərəsi üçün: nişan və etibarlılıq.</summary>
        [HttpGet]
        public async Task<IActionResult> QrInfo(long id)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.GetAsync($"api/coworking/subscriptions/{id}/qr");
            if (!response.IsSuccessStatusCode)
                return StatusCode((int)response.StatusCode, new { error = await TryReadErrorAsync(response) ?? "QR kod alınmadı." });

            var qr = await response.Content.ReadFromJsonAsync<CoworkingQrDto>(JsonOptions);
            return Json(new { token = qr?.Token, validFrom = qr?.ValidFrom.ToString("dd.MM.yyyy"), validTo = qr?.ValidTo.ToString("dd.MM.yyyy") });
        }

        private async Task<IActionResult> PostAsync(string url, object? body, string okText, string failText, string? returnUrl)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            HttpResponseMessage response;
            try
            {
                response = body == null
                    ? await client.PostAsync(url, null)
                    : await client.PostAsJsonAsync(url, body, JsonOptions);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                TempData["Error"] = "Server cavab vermir. Bir az sonra yenidən cəhd edin.";
                return Back(returnUrl);
            }

            if (response.IsSuccessStatusCode)
                TempData["Success"] = okText;
            else
                TempData["Error"] = await TryReadErrorAsync(response) ?? failText;

            return Back(returnUrl);
        }

        private IActionResult Back(string? returnUrl) =>
            !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? LocalRedirect(returnUrl)
                : RedirectToAction(nameof(Index));

        [HttpPost]
        public async Task<IActionResult> CancelSubscription(long id, string? reason, string? returnUrl)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "Ləğv səbəbi tələb olunur.";
                return Back(returnUrl);
            }

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var response = await client.DeleteAsync($"api/bookings/{id}?reason={Uri.EscapeDataString(reason.Trim())}");

            if (!response.IsSuccessStatusCode)
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Abunəlik ləğv edilərkən xəta baş verdi.";
            else
                TempData["Success"] = "Abunəlik ləğv edildi.";

            return Back(returnUrl);
        }

        /// <summary>Resepşn üçün: QR kodun nişanını və ya tam linkini yapışdırıb yoxlama səhifəsini açmaq.</summary>
        [HttpPost]
        public IActionResult Check(string? code)
        {
            var token = (code ?? string.Empty).Trim();

            var marker = token.IndexOf("/Qr/", StringComparison.OrdinalIgnoreCase);
            if (marker >= 0) token = token[(marker + 4)..];

            var cut = token.IndexOfAny(new[] { '/', '?', '#' });
            if (cut >= 0) token = token[..cut];

            if (token.Length == 0 || token.Length > 64 || !token.Contains('.'))
            {
                TempData["Error"] = "QR kodu və ya linki düzgün daxil edin.";
                return RedirectToAction(nameof(Index));
            }

            return Redirect("/Qr/" + Uri.EscapeDataString(token));
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            if (await GetSpaceAsync(client) != null)
            {
                TempData["Error"] = "Coworking məkanı artıq yaradılıb.";
                return RedirectToAction(nameof(Index));
            }

            var vm = new RoomFormVM { Type = RoomType.Coworking, Tier = RoomTier.Standard };
            await LoadFormOptionsAsync(vm);
            // Coworking üçün standart avadanlıqlar əvvəlcədən işarələnir.
            vm.SelectedEquipmentIds = vm.AvailableEquipment
                .Where(e => (e.DefaultRoomTypes & CoworkingFlag) != 0)
                .Select(e => e.Id)
                .ToList();
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Create(RoomFormVM model)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            if (await GetSpaceAsync(client) != null)
            {
                TempData["Error"] = "Coworking məkanı artıq yaradılıb.";
                return RedirectToAction(nameof(Index));
            }

            model.Type = RoomType.Coworking;
            model.Tier = RoomTier.Standard;

            var photoCount = model.Photos?.Count ?? 0;
            if (photoCount != RequiredPhotos)
            {
                ModelState.AddModelError(nameof(model.Photos),
                    photoCount == 0
                        ? "Şəkil yüklənməlidir. Seçdiyiniz 1-ci şəkil əsas olacaq."
                        : $"Dəqiq {RequiredPhotos} şəkil seçməlisiniz (seçilən: {photoCount}).");
            }
            else
            {
                ValidatePhotos(model.Photos!, nameof(model.Photos));
            }

            if (!ModelState.IsValid)
            {
                await LoadFormOptionsAsync(model);
                return View(model);
            }

            var response = await client.PostRoomWithPhotosAsync(
                "api/rooms",
                model.Name,
                model.Capacity,
                model.FloorId,
                RoomTier.Standard.ToString(),
                RoomType.Coworking.ToString(),
                model.SelectedEquipmentIds,
                model.Photos!);

            if (!response.IsSuccessStatusCode)
            {
                await AddApiErrorAsync(response);
                await LoadFormOptionsAsync(model);
                return View(model);
            }

            TempData["Success"] = "Coworking məkanı yaradıldı.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var space = await GetSpaceAsync(client);
            if (space == null)
            {
                TempData["Error"] = "Coworking məkanı hələ yaradılmayıb.";
                return RedirectToAction(nameof(Index));
            }

            var vm = new RoomFormVM
            {
                Id = space.Id,
                Name = space.Name,
                Capacity = space.Capacity,
                FloorId = space.FloorId,
                SelectedEquipmentIds = space.Equipment.Select(e => e.Id).ToList(),
                Type = RoomType.Coworking,
                Tier = space.Tier,
                ExistingPhotos = space.Photos
            };

            await LoadFormOptionsAsync(vm);
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(RoomFormVM model)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var space = await GetSpaceAsync(client);
            if (space == null)
            {
                TempData["Error"] = "Coworking məkanı hələ yaradılmayıb.";
                return RedirectToAction(nameof(Index));
            }

            model.Id = space.Id;
            model.Type = RoomType.Coworking;
            model.Tier = space.Tier;
            model.ExistingPhotos = space.Photos;

            if (!ModelState.IsValid)
            {
                await LoadFormOptionsAsync(model);
                return View(model);
            }

            var response = await client.PutAsJsonAsync($"api/rooms/{space.Id}", new
            {
                Name = model.Name,
                Capacity = model.Capacity,
                FloorId = model.FloorId,
                EquipmentIds = model.SelectedEquipmentIds
            });

            if (!response.IsSuccessStatusCode)
            {
                await AddApiErrorAsync(response);
                await LoadFormOptionsAsync(model);
                return View(model);
            }

            TempData["Success"] = "Coworking məlumatları yeniləndi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ReplacePhoto(long photoId, IFormFile photo)
        {
            if (photo == null || photo.Length == 0)
            {
                TempData["Error"] = "Şəkil seçilməyib.";
                return RedirectToAction(nameof(Edit));
            }

            if (!ValidatePhotos(new List<IFormFile> { photo }, "photo"))
            {
                TempData["Error"] = string.Join(" ",
                    ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                return RedirectToAction(nameof(Edit));
            }

            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var space = await GetSpaceAsync(client);
            if (space == null)
                return RedirectToAction(nameof(Index));

            var response = await client.PutPhotoAsync($"api/rooms/{space.Id}/photos/{photoId}", photo);
            if (!response.IsSuccessStatusCode)
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Şəkil dəyişdirilərkən xəta baş verdi.";
            else
                TempData["Success"] = "Şəkil dəyişdirildi.";

            return RedirectToAction(nameof(Edit));
        }

        [HttpPost]
        public async Task<IActionResult> SetMainPhoto(long photoId)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");
            var space = await GetSpaceAsync(client);
            if (space == null)
                return RedirectToAction(nameof(Index));

            var response = await client.PutAsync($"api/rooms/{space.Id}/photos/{photoId}/main", null);
            if (!response.IsSuccessStatusCode)
                TempData["Error"] = await TryReadErrorAsync(response) ?? "Əsas şəkil təyin edilərkən xəta baş verdi.";
            else
                TempData["Success"] = "Əsas şəkil dəyişdirildi.";

            return RedirectToAction(nameof(Edit));
        }

        private static async Task<RoomDto?> GetSpaceAsync(HttpClient client)
        {
            var response = await client.GetAsync("api/rooms?type=Coworking&pageSize=1");
            if (!response.IsSuccessStatusCode)
                return null;

            var paged = await response.Content.ReadFromJsonAsync<PagedResultDto<RoomDto>>(JsonOptions);
            return paged?.Items.FirstOrDefault();
        }

        private async Task LoadFormOptionsAsync(RoomFormVM vm)
        {
            var client = _httpClientFactory.CreateClient("MeetingRoomApi");

            var floorsResponse = await client.GetAsync("api/floors?pageSize=1000");
            vm.AvailableFloors = floorsResponse.IsSuccessStatusCode
                ? (await floorsResponse.Content.ReadFromJsonAsync<PagedResultDto<FloorDto>>(JsonOptions))?.Items ?? new()
                : new List<FloorDto>();

            var equipmentResponse = await client.GetAsync("api/equipment?pageSize=1000");
            vm.AvailableEquipment = equipmentResponse.IsSuccessStatusCode
                ? (await equipmentResponse.Content.ReadFromJsonAsync<PagedResultDto<EquipmentDto>>(JsonOptions))?.Items ?? new()
                : new List<EquipmentDto>();
        }

        private bool ValidatePhotos(List<IFormFile> photos, string fieldName)
        {
            foreach (var photo in photos)
            {
                if (!photo.ValidateSize(FileSize.MB, MaxPhotoSizeMb))
                {
                    ModelState.AddModelError(fieldName, $"\"{photo.FileName}\" {MaxPhotoSizeMb}MB-dan böyükdür.");
                    return false;
                }

                if (!photo.ValidateType("image"))
                {
                    ModelState.AddModelError(fieldName, $"\"{photo.FileName}\" şəkil faylı deyil (jpg, png, webp qəbul olunur).");
                    return false;
                }
            }

            return true;
        }

        private async Task AddApiErrorAsync(HttpResponseMessage response)
        {
            var error = await TryReadErrorAsync(response);
            ModelState.AddModelError(string.Empty, error ?? "Xəta baş verdi, zəhmət olmasa yenidən cəhd edin.");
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
