using System.Net.Http.Headers;

namespace MeetingRoomSystem.Web.Utilities.Extensions
{
    public static class HttpClientPhotoExtensions
    {
        public static async Task<HttpResponseMessage> PostPhotoAsync(this HttpClient client, string url, IFormFile photo)
        {
            using var content = new MultipartFormDataContent();
            await using var fileStream = photo.OpenReadStream();
            using var streamContent = new StreamContent(fileStream);

            if (!string.IsNullOrEmpty(photo.ContentType))
                streamContent.Headers.ContentType = MediaTypeHeaderValue.Parse(photo.ContentType);

            content.Add(streamContent, "photo", photo.FileName);

            return await client.PostAsync(url, content);
        }

        public static async Task<HttpResponseMessage> PostPhotosAsync(this HttpClient client, string url, List<IFormFile> photos)
        {
            using var content = new MultipartFormDataContent();

            foreach (var photo in photos)
            {
                var streamContent = new StreamContent(photo.OpenReadStream());

                if (!string.IsNullOrEmpty(photo.ContentType))
                    streamContent.Headers.ContentType = MediaTypeHeaderValue.Parse(photo.ContentType);

                content.Add(streamContent, "photos", photo.FileName);
            }

            return await client.PostAsync(url, content);
        }
    }
}