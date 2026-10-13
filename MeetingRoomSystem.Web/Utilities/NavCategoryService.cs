using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.Utilities
{
    public record NavCategoryVM(RoomType Type, string Label, string Desc, int Count, string? PhotoUrl);

    public class NavCategoryService
    {
        private const string CacheKey = "nav-categories";

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private static readonly (RoomType Type, string Label, string Desc)[] Defs =
        {
            (RoomType.MeetingRoom, "Görüş otaqları", "Kiçik komandalar və müzakirələr"),
            (RoomType.ConferenceHall, "Konfrans zalları", "Təqdimat və böyük tədbirlər"),
            (RoomType.Office, "Ofislər", "Aylıq icarəyə ayrıca ofis"),
            (RoomType.Coworking, "Coworking", "Aylıq iş yeri, 24 saat"),
        };

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IMemoryCache _cache;

        public NavCategoryService(IHttpClientFactory httpClientFactory, IMemoryCache cache)
        {
            _httpClientFactory = httpClientFactory;
            _cache = cache;
        }

        public async Task<IReadOnlyList<NavCategoryVM>> GetAsync()
        {
            if (_cache.TryGetValue(CacheKey, out List<NavCategoryVM>? cached) && cached != null)
                return cached;

            var allOk = true;
            var list = new List<NavCategoryVM>();

            try
            {
                var client = _httpClientFactory.CreateClient("MeetingRoomApi");
                var tasks = Defs.Select(d => LoadAsync(client, d.Type)).ToArray();
                var results = await Task.WhenAll(tasks);

                for (var i = 0; i < Defs.Length; i++)
                {
                    var (ok, count, photo) = results[i];
                    if (!ok) allOk = false;
                    list.Add(new NavCategoryVM(Defs[i].Type, Defs[i].Label, Defs[i].Desc, count, photo));
                }
            }
            catch
            {
                allOk = false;
                list = Defs.Select(d => new NavCategoryVM(d.Type, d.Label, d.Desc, 0, null)).ToList();
            }

            if (allOk)
                _cache.Set(CacheKey, list, TimeSpan.FromMinutes(5));

            return list;
        }

        private static async Task<(bool Ok, int Count, string? Photo)> LoadAsync(HttpClient client, RoomType type)
        {
            try
            {
                var response = await client.GetAsync($"api/public/rooms?type={type}&pageSize=1");
                if (!response.IsSuccessStatusCode)
                    return (false, 0, null);

                var paged = await response.Content.ReadFromJsonAsync<PagedResultDto<PublicRoomDto>>(JsonOptions);
                var first = paged?.Items.FirstOrDefault();
                var photo = first?.Photos.FirstOrDefault(p => p.IsMain)?.PhotoUrl
                            ?? first?.Photos.FirstOrDefault()?.PhotoUrl;
                return (true, paged?.TotalCount ?? 0, photo);
            }
            catch
            {
                return (false, 0, null);
            }
        }
    }
}
