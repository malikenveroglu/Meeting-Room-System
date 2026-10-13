using System.ComponentModel.DataAnnotations;

namespace MeetingRoomSystem.Web.ViewModels.Contact
{
    public class ContactVM
    {
        [Required(ErrorMessage = "Ad və soyadı daxil edin.")]
        [StringLength(80, ErrorMessage = "Ad çox uzundur.")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-poçtu daxil edin.")]
        [EmailAddress(ErrorMessage = "E-poçt düzgün deyil.")]
        [StringLength(120)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mövzunu seçin.")]
        [StringLength(40)]
        public string Topic { get; set; } = "Ümumi sual";

        [Required(ErrorMessage = "Mesajı yazın.")]
        [StringLength(2000, MinimumLength = 10, ErrorMessage = "Mesaj 10–2000 simvol olmalıdır.")]
        public string Message { get; set; } = string.Empty;

        public bool IsAuthenticated { get; set; }
    }
}
