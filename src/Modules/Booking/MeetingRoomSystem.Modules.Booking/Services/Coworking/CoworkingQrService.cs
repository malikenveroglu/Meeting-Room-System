using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace MeetingRoomSystem.Modules.Booking.Services.Coworking
{
    internal class CoworkingQrService : ICoworkingQrService
    {
        private readonly byte[] _key;

        public CoworkingQrService(IConfiguration configuration)
        {
            var secret = configuration["Coworking:QrSecret"];
            if (string.IsNullOrWhiteSpace(secret))
                secret = configuration["Jwt:SecretKey"];

            if (string.IsNullOrWhiteSpace(secret))
                throw new InvalidOperationException("QR kod üçün gizli açar yoxdur: Coworking:QrSecret (və ya Jwt:SecretKey) təyin edin.");

            _key = Encoding.UTF8.GetBytes("coworking-qr:" + secret);
        }

        public string CreateToken(long bookingId) => $"{bookingId.ToString(CultureInfo.InvariantCulture)}.{Sign(bookingId)}";

        public bool TryReadToken(string? token, out long bookingId)
        {
            bookingId = 0;
            if (string.IsNullOrWhiteSpace(token) || token.Length > 64) return false;

            var dot = token.IndexOf('.');
            if (dot <= 0 || dot == token.Length - 1) return false;

            if (!long.TryParse(token.AsSpan(0, dot), NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id <= 0)
                return false;

            var given = Encoding.UTF8.GetBytes(token[(dot + 1)..]);
            var expected = Encoding.UTF8.GetBytes(Sign(id));
            if (!CryptographicOperations.FixedTimeEquals(given, expected)) return false;

            bookingId = id;
            return true;
        }

        private string Sign(long bookingId)
        {
            var hash = HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(bookingId.ToString(CultureInfo.InvariantCulture)));
            return Convert.ToBase64String(hash, 0, 16).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
    }
}
