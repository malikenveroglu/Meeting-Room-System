using System.ComponentModel.DataAnnotations;

namespace MeetingRoomSystem.Web.ViewModels.Profiles
{
    public class ChangePasswordVM
    {
        [Required(ErrorMessage = "Cari parol tələb olunur.")]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yeni parol tələb olunur.")]
        [MinLength(6, ErrorMessage = "Parol ən azı 6 simvoldan ibarət olmalıdır.")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yeni parolu təsdiqləyin.")]
        [DataType(DataType.Password)]
        [Compare(nameof(NewPassword), ErrorMessage = "Parollar uyğun gəlmir.")]
        public string ConfirmNewPassword { get; set; } = string.Empty;
    }
}