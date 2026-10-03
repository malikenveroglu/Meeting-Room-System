using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.Utilities.Extensions
{
    public static class FileValidator
    {
        public static bool ValidateSize(this IFormFile file, FileSize unit, int size)
        {
            return unit switch
            {
                FileSize.KB => file.Length < size * 1024L,
                FileSize.MB => file.Length < size * 1024L * 1024L,
                FileSize.GB => file.Length < size * 1024L * 1024L * 1024L,
                _ => false
            };
        }

        public static bool ValidateType(this IFormFile file, string type)
        {
            return !string.IsNullOrEmpty(file.ContentType)
                && file.ContentType.Contains(type, StringComparison.OrdinalIgnoreCase);
        }
    }
}