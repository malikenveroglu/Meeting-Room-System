using System.ComponentModel.DataAnnotations;
using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.ViewModels.Admin.Bookings
{
    public class BookingEditVM
    {
        public long Id { get; set; }

        public string RoomName { get; set; } = string.Empty;
        public long RoomId { get; set; }
        public decimal CurrentPrice { get; set; }
        public int ParticipantsCount => string.IsNullOrWhiteSpace(ParticipantsRaw)
            ? 0
            : ParticipantsRaw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Length;
        public string OrganiserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Başlıq tələb olunur.")]
        [Display(Name = "Başlıq")]
        public string Title { get; set; } = string.Empty;

        [Display(Name = "Başlanğıc")]
        public DateTime StartTime { get; set; }

        [Display(Name = "Bitmə")]
        public DateTime EndTime { get; set; }

        [Display(Name = "Bron tipi")]
        public BookingType Type { get; set; }

        [Display(Name = "İştirakçılar (vergüllə ayrılmış)")]
        public string? ParticipantsRaw { get; set; }
    }
}