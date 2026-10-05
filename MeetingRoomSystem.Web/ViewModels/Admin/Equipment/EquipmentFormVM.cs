using System.ComponentModel.DataAnnotations;

namespace MeetingRoomSystem.Web.ViewModels.Admin.Equipment
{
    public class EquipmentFormVM
    {
        public long? Id { get; set; }

        [Required(ErrorMessage = "Avadanlıq adı tələb olunur.")]
        [MaxLength(100, ErrorMessage = "Avadanlıq adı 100 simvoldan uzun ola bilməz.")]
        [Display(Name = "Avadanlıq adı")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Şəkil")]
        public IFormFile? Photo { get; set; }

        public string? ExistingPhotoUrl { get; set; }
    }
}