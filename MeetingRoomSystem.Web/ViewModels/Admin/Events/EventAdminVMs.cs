using System.ComponentModel.DataAnnotations;
using MeetingRoomSystem.Web.Models;

namespace MeetingRoomSystem.Web.ViewModels.Admin.Events
{
    public class EventListVM
    {
        public AdminEventListDto Result { get; set; } = new(new List<AdminEventListItemDto>(), 0, 1, 15, 0, 0);
        public string? Search { get; set; }
        public string? Status { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public int Page { get; set; } = 1;
        public int TotalPages => Result.PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(Result.TotalCount / (double)Result.PageSize));
    }

    public record EventHallOption(long Id, string Name, int Capacity);

    public class EventFormVM
    {
        public long? Id { get; set; }
        public string? Code { get; set; }

        [Required(ErrorMessage = "Başlığı daxil edin.")]
        [StringLength(200, MinimumLength = 3, ErrorMessage = "Başlıq 3–200 simvol olmalıdır.")]
        [Display(Name = "Başlıq")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Növü seçin.")]
        [Display(Name = "Növ")]
        public string Category { get; set; } = "Brifinq";

        [StringLength(4000)]
        [Display(Name = "Təsvir")]
        public string? Description { get; set; }

        [StringLength(2000)]
        [Display(Name = "Proqram")]
        public string? ProgramText { get; set; }

        [Required(ErrorMessage = "Natiqin adını daxil edin.")]
        [StringLength(150)]
        [Display(Name = "Natiqin adı")]
        public string SpeakerName { get; set; } = string.Empty;

        [StringLength(200)]
        [Display(Name = "Natiqin vəzifəsi")]
        public string? SpeakerTitle { get; set; }

        [StringLength(1500)]
        [Display(Name = "Natiq haqqında")]
        public string? SpeakerBio { get; set; }

        [Required(ErrorMessage = "Təşkilatçını daxil edin.")]
        [StringLength(200)]
        [Display(Name = "Təşkilatçı")]
        public string OrganizerName { get; set; } = string.Empty;

        [StringLength(300)]
        [Display(Name = "Təşkilatçının əlaqəsi")]
        public string? OrganizerContact { get; set; }

        [Range(1, long.MaxValue, ErrorMessage = "Zalı seçin.")]
        [Display(Name = "Zal")]
        public long RoomId { get; set; }

        [Display(Name = "Başlama")]
        public DateTime StartTime { get; set; }

        [Display(Name = "Bitmə")]
        public DateTime EndTime { get; set; }

        [Range(10, 400, ErrorMessage = "Yer sayı 10–400 arasında olmalıdır.")]
        [Display(Name = "Yer sayı")]
        public int Capacity { get; set; } = 60;

        public string? RowCategories { get; set; }

        [Display(Name = "VIP qiyməti")]
        public string? VipPrice { get; set; }

        [Display(Name = "Premium qiyməti")]
        public string? PremiumPrice { get; set; }

        [Display(Name = "Standart qiyməti")]
        public string? StandardPrice { get; set; }

        [Range(0, 100, ErrorMessage = "Pay 0–100 arasında olmalıdır.")]
        [Display(Name = "Təşkilatçı payı (%)")]
        public int OrganizerSharePercent { get; set; } = 50;

        [Display(Name = "Dərc et")]
        public bool Publish { get; set; }

        public IFormFile? Image { get; set; }
        public bool RemoveImage { get; set; }

        public string? ImageUrl { get; set; }
        public bool HasSales { get; set; }
        public List<EventHallOption> Halls { get; set; } = new();
        public string[] Categories { get; set; } = Array.Empty<string>();
    }

    public class EventAdminDetailsVM
    {
        public AdminEventDetailsDto Event { get; set; } = null!;
    }

    public class EventCheckInVM
    {
        public AdminEventDetailsDto Event { get; set; } = null!;
    }
}
