using System.ComponentModel.DataAnnotations;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities.Enums;
using MeetingRoomSystem.Web.Utilities;

namespace MeetingRoomSystem.Web.ViewModels.Admin.Bookings
{
    public class BookingCreateVM
    {
        [Display(Name = "Təşkilatçı")]
        public string? OrganiserId { get; set; }

        [Display(Name = "Başlanğıc")]
        public DateTime StartTime { get; set; } = BakuTime.Today.AddHours(9);

        [Display(Name = "Bitmə")]
        public DateTime EndTime { get; set; } = BakuTime.Today.AddHours(10);

        [Display(Name = "Bron tipi")]
        public BookingType Type { get; set; } = BookingType.Hourly;

        [Display(Name = "Min. tutum")]
        public int? MinCapacity { get; set; }

        [Display(Name = "Mərtəbə")]
        public long? FloorId { get; set; }

        public List<long> SelectedEquipmentIds { get; set; } = new();

        public long? RoomId { get; set; }

        [Display(Name = "Başlıq")]
        public string? Title { get; set; }

        [Display(Name = "İştirakçılar (vergüllə ayrılmış)")]
        public string? ParticipantsRaw { get; set; }

        public List<UserDto> AvailableOrganisers { get; set; } = new();
        public List<FloorDto> AvailableFloors { get; set; } = new();
        public List<EquipmentDto> AvailableEquipment { get; set; } = new();
        public List<RoomDto> AvailableRooms { get; set; } = new();
        public bool SearchPerformed { get; set; }
    }
}