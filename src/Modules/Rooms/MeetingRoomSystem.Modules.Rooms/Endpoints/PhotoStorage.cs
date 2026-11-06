using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace MeetingRoomSystem.Modules.Rooms.Endpoints
{
    internal static class PhotoStorage
    {
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxBytes = 5 * 1024 * 1024;

        public static async Task<string?> SaveAsync(IFormFile file, IWebHostEnvironment env, string folder)
        {
            if (file.Length == 0 || file.Length > MaxBytes)
                return null;

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
                return null;

            var webRoot = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
            var targetDir = Path.Combine(webRoot, "uploads", folder);
            Directory.CreateDirectory(targetDir);

            var fileName = $"{Guid.NewGuid()}{ext}";
            var fullPath = Path.Combine(targetDir, fileName);

            await using (var stream = File.Create(fullPath))
            {
                await file.CopyToAsync(stream);
            }

            return $"/uploads/{folder}/{fileName}";
        }

        public static void DeleteIfExists(string? relativeUrl, IWebHostEnvironment env)
        {
            if (string.IsNullOrWhiteSpace(relativeUrl)) return;

            var webRoot = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
            var uploadsRoot = Path.GetFullPath(Path.Combine(webRoot, "uploads")) + Path.DirectorySeparatorChar;
            var fullPath = Path.GetFullPath(
                Path.Combine(webRoot, relativeUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));

            if (!fullPath.StartsWith(uploadsRoot, StringComparison.OrdinalIgnoreCase)) return;

            if (File.Exists(fullPath)) File.Delete(fullPath);
        }
    }
}