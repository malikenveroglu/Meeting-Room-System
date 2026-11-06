using System.ComponentModel.DataAnnotations;
using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.ViewModels.Admin.Equipment
{
    public class EquipmentFormVM
    {
        public long? Id { get; set; }

        [Required(ErrorMessage = "Avadanlıq adı tələb olunur.")]
        [MaxLength(100, ErrorMessage = "Avadanlıq adı 100 simvoldan uzun ola bilməz.")]
        [Display(Name = "Avadanlıq adı")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Standart olduğu otaq növləri")]
        public List<RoomType> DefaultForRoomTypes { get; set; } = new();

        [Display(Name = "Standart olduğu səviyyələr")]
        public List<RoomTier> DefaultForTiers { get; set; } = new();

        [Display(Name = "Şəkil")]
        public IFormFile? Photo { get; set; }

        public string? ExistingPhotoUrl { get; set; }
    }
}