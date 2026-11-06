using System.ComponentModel.DataAnnotations;

namespace MeetingRoomSystem.Web.ViewModels.Accounts
{
    public class LoginVM
    {
        [Required(ErrorMessage = "İstifadəçi adı tələb olunur.")]
        public string UserName { get; set; } = null!;

        [Required(ErrorMessage = "Parol tələb olunur.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = null!;
        public string? ReturnUrl { get; set; }
    }
}