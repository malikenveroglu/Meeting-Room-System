using System.ComponentModel.DataAnnotations;

namespace MeetingRoomSystem.Web.ViewModels.Accounts
{
    public class RegisterVM
    {
        [Required(ErrorMessage = "Ad tələb olunur.")]
        public string Name { get; set; } = null!;

        [Required(ErrorMessage = "Soyad tələb olunur.")]
        public string Surname { get; set; } = null!;

        [Required(ErrorMessage = "İstifadəçi adı tələb olunur.")]
        public string Username { get; set; } = null!;

        [Required(ErrorMessage = "Email tələb olunur.")]
        [EmailAddress(ErrorMessage = "Email formatı düzgün deyil.")]
        public string Email { get; set; } = null!;

        [MaxLength(100, ErrorMessage = "Şirkət adı 100 simvoldan uzun ola bilməz.")]
        public string? Company { get; set; }

        [Required(ErrorMessage = "Parol tələb olunur.")]
        [MinLength(6, ErrorMessage = "Parol ən azı 6 simvoldan ibarət olmalıdır.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = null!;

        [Required(ErrorMessage = "Parolu təsdiqləyin.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Parollar uyğun gəlmir.")]
        public string ConfirmPassword { get; set; } = null!;
    }
}