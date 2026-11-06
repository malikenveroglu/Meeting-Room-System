using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QRCoder;
using MeetingRoomSystem.Web.Models;

namespace MeetingRoomSystem.Web.Controllers
{
    [AllowAnonymous]
    public class QrController : Controller
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly IHttpClientFactory _httpClientFactory;

        public QrController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet("/Qr/{token}")]
        public async Task<IActionResult> Verify(string token)
        {
            var result = await LoadAsync(token);
            Response.Headers["Cache-Control"] = "no-store";
            return View(result ?? new CoworkingVerifyDto("invalid", false, null, null, null, null));
        }

        [HttpGet("/Qr/{token}/image")]
        public async Task<IActionResult> Image(string token, bool download = false)
        {
            var result = await LoadAsync(token);
            if (result == null || result.State == "invalid")
                return NotFound();

            var url = $"{Request.Scheme}://{Request.Host}/Qr/{token}";

            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.M);

            var png = new PngByteQRCode(data).GetGraphic(download ? 20 : 10);

            if (download)
            {
                Response.Headers["Cache-Control"] = "no-store";
                return File(png, "image/png", "coworking-qr.png");
            }

            Response.Headers["Cache-Control"] = "public, max-age=3600";
            return File(png, "image/png");
        }

        private async Task<CoworkingVerifyDto?> LoadAsync(string token)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                var response = await client.GetAsync($"api/coworking/verify/{Uri.EscapeDataString(token)}");
                if (!response.IsSuccessStatusCode) return null;
                return await response.Content.ReadFromJsonAsync<CoworkingVerifyDto>(JsonOptions);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                return null;
            }
        }
    }
}
