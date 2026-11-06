using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.ViewModels.Rooms
{
    public record CoworkingPlanVM(int Months, decimal Price, string Title, string Sub, bool Best = false);

    public record RoomCardVM(PublicRoomDto Room, RoomDto? Price, string? DateText, string? FromText, string? ToText, RoomRatingDto? Rating = null, string? EndDateText = null);

    public class RoomsIndexVM
    {
        public DateTime? Date { get; set; }
        public DateTime? EndDate { get; set; }
        public TimeSpan? From { get; set; }
        public TimeSpan? To { get; set; }
        public RoomType? Type { get; set; }
        public int? MinCapacity { get; set; }
        public long? FloorId { get; set; }
        public List<long> EquipmentIds { get; set; } = new();

        [BindNever, ValidateNever]
        public List<RoomCardVM> Rooms { get; set; } = new();

        [BindNever, ValidateNever]
        public List<PublicFloorDto> Floors { get; set; } = new();

        [BindNever, ValidateNever]
        public List<EquipmentDto> Equipment { get; set; } = new();

        [BindNever, ValidateNever]
        public PublicRoomDto? Coworking { get; set; }

        [BindNever, ValidateNever]
        public RoomDto? CoworkingPrice { get; set; }

        [BindNever, ValidateNever]
        public bool IsAuthenticated { get; set; }

        [BindNever, ValidateNever]
        public bool CoworkingOnly { get; set; }

        [BindNever, ValidateNever]
        public bool SearchActive { get; set; }

        [BindNever, ValidateNever]
        public string? SearchError { get; set; }

        [BindNever, ValidateNever]
        public string? SearchNote { get; set; }

        public static IReadOnlyList<CoworkingPlanVM> CoworkingPlans { get; } = new List<CoworkingPlanVM>
        {
            new(1, 50m, "1 ay", "Başlamaq üçün"),
            new(6, 200m, "6 ay", "Sərfəli"),
            new(12, 450m, "12 ay", "İllik abunəlik", true),
        };
    }
}
