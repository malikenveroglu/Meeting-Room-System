using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace MeetingRoomSystem.Modules.Identity.Services.Implementations
{
    internal static class AvatarStorage
    {
        public const long MaxBytes = 2 * 1024 * 1024;
        private const string Folder = "avatars";

        public static async Task<string> SaveAsync(IFormFile file, IWebHostEnvironment env, CancellationToken ct)
        {
            if (file.Length == 0)
                throw new ArgumentException("Şəkil faylı boşdur.");
            if (file.Length > MaxBytes)
                throw new ArgumentException("Şəkil 2 MB-dan böyük ola bilməz.");

            await using var input = file.OpenReadStream();
            var header = new byte[12];
            var read = await input.ReadAsync(header.AsMemory(0, header.Length), ct);

            var ext = DetectExtension(header, read)
                ?? throw new ArgumentException("Yalnız JPG, PNG və ya WebP şəkli yükləmək olar.");

            input.Position = 0;

            var webRoot = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
            var dir = Path.Combine(webRoot, "uploads", Folder);
            Directory.CreateDirectory(dir);

            var fileName = $"{Guid.NewGuid():N}{ext}";
            await using (var output = File.Create(Path.Combine(dir, fileName)))
            {
                await input.CopyToAsync(output, ct);
            }

            return $"/uploads/{Folder}/{fileName}";
        }

        public static void DeleteIfExists(string? relativeUrl, IWebHostEnvironment env)
        {
            if (string.IsNullOrWhiteSpace(relativeUrl)) return;

            var webRoot = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
            var root = Path.GetFullPath(Path.Combine(webRoot, "uploads", Folder)) + Path.DirectorySeparatorChar;
            var full = Path.GetFullPath(
                Path.Combine(webRoot, relativeUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));

            if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase)) return;
            if (File.Exists(full)) File.Delete(full);
        }

        private static string? DetectExtension(byte[] h, int len)
        {
            if (len >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) return ".jpg";
            if (len >= 8 && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47
                && h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A) return ".png";
            if (len >= 12 && h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F'
                && h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P') return ".webp";
            return null;
        }
    }
}
