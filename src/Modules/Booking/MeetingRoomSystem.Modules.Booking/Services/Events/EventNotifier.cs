using System.Globalization;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Services.Notifications;
using MeetingRoomSystem.Modules.Identity.Features.Users.Queries.GetUserById;
using MeetingRoomSystem.Shared.Email;

namespace MeetingRoomSystem.Modules.Booking.Services.Events
{
    public interface IEventNotifier
    {
        Task TicketsPurchasedAsync(Event ev, EventOrder order, IReadOnlyList<EventTicket> tickets);

        Task<bool> ResendTicketsAsync(Event ev, EventOrder order, IReadOnlyList<EventTicket> tickets);

        Task EventCancelledAsync(Event ev, EventOrder order, decimal refunded, string? reason);
    }

    internal class EventNotifier : IEventNotifier
    {
        private readonly IEmailSender _emailSender;
        private readonly IMediator _mediator;
        private readonly IConfiguration _configuration;
        private readonly IEventTicketTokenService _tokens;
        private readonly INotificationService _notifications;
        private readonly ILogger<EventNotifier> _logger;

        public EventNotifier(
            IEmailSender emailSender,
            IMediator mediator,
            IConfiguration configuration,
            IEventTicketTokenService tokens,
            INotificationService notifications,
            ILogger<EventNotifier> logger)
        {
            _emailSender = emailSender;
            _mediator = mediator;
            _configuration = configuration;
            _tokens = tokens;
            _notifications = notifications;
            _logger = logger;
        }

        private string Web => (_configuration["WebClientUrl"] ?? "https://localhost:7100").TrimEnd('/');

        public async Task TicketsPurchasedAsync(Event ev, EventOrder order, IReadOnlyList<EventTicket> tickets)
        {
            try
            {
                await _notifications.AddForUserAsync(
                    order.UserId,
                    "Biletləriniz hazırdır",
                    $"{ev.Title} ({ev.Code}), {tickets.Count} bilet. QR kodlar e-poçtunuza göndərildi.",
                    $"/Profile/Tickets?open={order.Id}");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Bilet bildirişi yaradıla bilmədi: sifariş {OrderId}", order.Id);
            }

            await SendTicketsEmailAsync(ev, order, tickets);
        }

        public async Task<bool> ResendTicketsAsync(Event ev, EventOrder order, IReadOnlyList<EventTicket> tickets)
            => await SendTicketsEmailAsync(ev, order, tickets);

        private async Task<bool> SendTicketsEmailAsync(Event ev, EventOrder order, IReadOnlyList<EventTicket> tickets)
        {
            try
            {
                var (email, name) = await ResolveRecipientAsync(order);
                if (email == null) return false;

                var lines = tickets.Select(t =>
                {
                    var token = _tokens.CreateToken(t.Id);
                    return new EventTicketEmailLine(
                        t.SeatLabel,
                        SeatLayout.CategoryName(t.Category),
                        t.HolderName,
                        t.TicketNo ?? string.Empty,
                        $"{Web}/Ticket/{token}/image",
                        $"{Web}/Ticket/{token}");
                }).ToList();

                await _emailSender.EnqueueAsync(EmailTemplates.EventTicketsPurchased(
                    email, name, ToInfo(ev), lines, tickets.Sum(t => t.Price), $"{Web}/Profile/Tickets?open={order.Id}"));
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Bilet e-poçtu göndərilə bilmədi: sifariş {OrderId}", order.Id);
                return false;
            }
        }

        public async Task EventCancelledAsync(Event ev, EventOrder order, decimal refunded, string? reason)
        {
            try
            {
                await _notifications.AddForUserAsync(
                    order.UserId,
                    "Tədbir ləğv edildi",
                    $"{ev.Title} ({ev.Code}) ləğv olundu. {refunded:0.##} ₼ qaytarıldı.",
                    $"/Profile/Tickets?open={order.Id}");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Ləğv bildirişi yaradıla bilmədi: sifariş {OrderId}", order.Id);
            }

            try
            {
                var (email, name) = await ResolveRecipientAsync(order);
                if (email == null) return;

                await _emailSender.EnqueueAsync(EmailTemplates.EventCancelledRefund(email, name, ToInfo(ev), refunded, reason));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Tədbir ləğvi e-poçtu göndərilə bilmədi: sifariş {OrderId}", order.Id);
            }
        }

        private async Task<(string? Email, string Name)> ResolveRecipientAsync(EventOrder order)
        {
            var email = order.UserEmail;
            var name = order.UserName;

            if (string.IsNullOrWhiteSpace(email))
            {
                try
                {
                    var user = await _mediator.Send(new GetUserByIdQuery(order.UserId));
                    email = user.Email;
                    var full = $"{user.Name} {user.Surname}".Trim();
                    if (full.Length > 0) name = full;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Bilet üçün istifadəçi tapılmadı: {UserId}", order.UserId);
                }
            }

            return (string.IsNullOrWhiteSpace(email) ? null : email, name);
        }

        private static EventEmailInfo ToInfo(Event ev)
        {
            var inv = CultureInfo.InvariantCulture;
            var dateText = ev.StartTime.Date == ev.EndTime.Date
                ? ev.StartTime.ToString("dd.MM.yyyy", inv)
                : $"{ev.StartTime.ToString("dd.MM.yyyy", inv)} – {ev.EndTime.ToString("dd.MM.yyyy", inv)}";
            var timeText = $"{ev.StartTime.ToString("HH:mm", inv)} – {ev.EndTime.ToString("HH:mm", inv)}";
            return new EventEmailInfo(ev.Code, ev.Title, dateText, timeText, ev.HallName, ev.SpeakerName);
        }
    }
}
