using System.ComponentModel.DataAnnotations;

namespace MeetingRoomSystem.Web.ViewModels.Admin.Floors
{
    public class FloorFormVM
    {
        public long? Id { get; set; }

        [Required(ErrorMessage = "Mərtəbə adı tələb olunur.")]
        [MaxLength(100, ErrorMessage = "Mərtəbə adı 100 simvoldan uzun ola bilməz.")]
        [Display(Name = "Mərtəbə adı")]
        public string Name { get; set; } = string.Empty;
    }
}