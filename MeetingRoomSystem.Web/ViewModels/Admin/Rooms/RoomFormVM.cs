using System.ComponentModel.DataAnnotations;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.ViewModels.Admin.Rooms
{
    public class RoomFormVM
    {
        public long? Id { get; set; }

        [Required(ErrorMessage = "Otaq adı tələb olunur.")]
        [MaxLength(150, ErrorMessage = "Otaq adı 150 simvoldan uzun ola bilməz.")]
        [Display(Name = "Otaq adı")]
        public string Name { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Tutum 0-dan böyük olmalıdır.")]
        [Display(Name = "Tutum")]
        public int Capacity { get; set; }

        [Range(1, long.MaxValue, ErrorMessage = "Mərtəbə seçilməlidir.")]
        [Display(Name = "Mərtəbə")]
        public long FloorId { get; set; }

        [Display(Name = "Avadanlıqlar")]
        public List<long> SelectedEquipmentIds { get; set; } = new();

        [Display(Name = "Otaq növü")]
        public RoomType Type { get; set; } = RoomType.MeetingRoom;

        [Display(Name = "Səviyyə")]
        public RoomTier Tier { get; set; } = RoomTier.Standard;

        [Display(Name = "Şəkillər")]
        public List<IFormFile>? Photos { get; set; }

        public List<RoomPhotoDto> ExistingPhotos { get; set; } = new();

        public List<FloorDto> AvailableFloors { get; set; } = new();
        public List<EquipmentDto> AvailableEquipment { get; set; } = new();
    }
}