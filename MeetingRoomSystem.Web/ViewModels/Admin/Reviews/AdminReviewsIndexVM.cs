using MeetingRoomSystem.Web.Models;

namespace MeetingRoomSystem.Web.ViewModels.Admin.Reviews
{
    public class AdminReviewsIndexVM
    {
        public PagedResultDto<AdminReviewDto> Result { get; set; } = new(new List<AdminReviewDto>(), 1, 15, 0);
        public List<RoomDto> Rooms { get; set; } = new();

        public bool? Hidden { get; set; }
        public int? Rating { get; set; }
        public long? RoomId { get; set; }
        public string? Reviewer { get; set; }
        public string? Text { get; set; }
    }
}
