using System.ComponentModel.DataAnnotations;

namespace MeetingRoomSystem.Web.ViewModels.Accounts
{
    public class CheckEmailVM
    {
        [Required(ErrorMessage = "Email tələb olunur.")]
        [EmailAddress(ErrorMessage = "Email ünvanı düzgün deyil.")]
        public string Email { get; set; } = null!;

        public string? Info { get; set; }
    }
}
