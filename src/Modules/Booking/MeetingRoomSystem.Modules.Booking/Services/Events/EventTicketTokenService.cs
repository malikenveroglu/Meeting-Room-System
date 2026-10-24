using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace MeetingRoomSystem.Modules.Booking.Services.Events
{
    public interface IEventTicketTokenService
    {
        string CreateToken(long ticketId);

        bool TryReadToken(string? token, out long ticketId);
    }

    internal class EventTicketTokenService : IEventTicketTokenService
    {
        private readonly byte[] _key;

        public EventTicketTokenService(IConfiguration configuration)
        {
            var secret = configuration["Events:QrSecret"];
            if (string.IsNullOrWhiteSpace(secret))
                secret = configuration["Coworking:QrSecret"];
            if (string.IsNullOrWhiteSpace(secret))
                secret = configuration["Jwt:SecretKey"];

            if (string.IsNullOrWhiteSpace(secret))
                throw new InvalidOperationException("Bilet QR kodu üçün gizli açar yoxdur: Events:QrSecret (və ya Jwt:SecretKey) təyin edin.");

            _key = Encoding.UTF8.GetBytes("event-ticket-qr:" + secret);
        }

        public string CreateToken(long ticketId) => $"{ticketId.ToString(CultureInfo.InvariantCulture)}.{Sign(ticketId)}";

        public bool TryReadToken(string? token, out long ticketId)
        {
            ticketId = 0;
            if (string.IsNullOrWhiteSpace(token) || token.Length > 64) return false;

            var dot = token.IndexOf('.');
            if (dot <= 0 || dot == token.Length - 1) return false;

            if (!long.TryParse(token.AsSpan(0, dot), NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id <= 0)
                return false;

            var given = Encoding.UTF8.GetBytes(token[(dot + 1)..]);
            var expected = Encoding.UTF8.GetBytes(Sign(id));
            if (!CryptographicOperations.FixedTimeEquals(given, expected)) return false;

            ticketId = id;
            return true;
        }

        private string Sign(long ticketId)
        {
            var hash = HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(ticketId.ToString(CultureInfo.InvariantCulture)));
            return Convert.ToBase64String(hash, 0, 16).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
    }
}
