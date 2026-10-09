using System.ComponentModel.DataAnnotations;

namespace MeetingRoomSystem.Web.ViewModels.Profiles
{
    public class ProfileEditVM
    {
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ad tələb olunur.")]
        [MaxLength(40, ErrorMessage = "Ad 40 simvoldan uzun ola bilməz.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyad tələb olunur.")]
        [MaxLength(40, ErrorMessage = "Soyad 40 simvoldan uzun ola bilməz.")]
        public string Surname { get; set; } = string.Empty;

        [MaxLength(100, ErrorMessage = "Şirkət adı 100 simvoldan uzun ola bilməz.")]
        public string? Company { get; set; }
    }
}