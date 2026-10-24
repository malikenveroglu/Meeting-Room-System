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
    public class TicketController : Controller
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly IHttpClientFactory _httpClientFactory;

        public TicketController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet("/Ticket/{token}")]
        public async Task<IActionResult> Verify(string token)
        {
            var result = await LoadAsync(token);
            Response.Headers["Cache-Control"] = "no-store";
            return View(result ?? new EventTicketVerifyDto("invalid", null, null, null, null, null, null, null, null));
        }

        [HttpGet("/Ticket/{token}/image")]
        public async Task<IActionResult> Image(string token, bool download = false)
        {
            var result = await LoadAsync(token);
            if (result == null || result.State == "invalid")
                return NotFound();

            var url = $"{Request.Scheme}://{Request.Host}/Ticket/{token}";

            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.M);

            var png = new PngByteQRCode(data).GetGraphic(download ? 20 : 10);

            if (download)
            {
                Response.Headers["Cache-Control"] = "no-store";
                return File(png, "image/png", $"bilet-{result.TicketNo ?? "qr"}.png");
            }

            Response.Headers["Cache-Control"] = "public, max-age=3600";
            return File(png, "image/png");
        }

        private async Task<EventTicketVerifyDto?> LoadAsync(string token)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                var response = await client.GetAsync($"api/events/tickets/verify/{Uri.EscapeDataString(token)}");
                if (!response.IsSuccessStatusCode) return null;
                return await response.Content.ReadFromJsonAsync<EventTicketVerifyDto>(JsonOptions);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                return null;
            }
        }
    }
}
