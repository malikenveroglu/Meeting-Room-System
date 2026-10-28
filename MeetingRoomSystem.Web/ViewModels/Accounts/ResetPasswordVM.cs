using System.ComponentModel.DataAnnotations;

namespace MeetingRoomSystem.Web.ViewModels.Accounts
{
    public class ResetPasswordVM
    {
        public string UserId { get; set; } = string.Empty;

        public string Token { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yeni parol tələb olunur.")]
        [MinLength(6, ErrorMessage = "Parol ən azı 6 simvoldan ibarət olmalıdır.")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = null!;

        [Required(ErrorMessage = "Parolu təsdiqləyin.")]
        [DataType(DataType.Password)]
        [Compare(nameof(NewPassword), ErrorMessage = "Parollar uyğun gəlmir.")]
        public string ConfirmNewPassword { get; set; } = null!;

        public bool InvalidLink { get; set; }
    }
}
