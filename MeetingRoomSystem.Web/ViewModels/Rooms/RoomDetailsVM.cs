using System.Globalization;
using MeetingRoomSystem.Web.Models;

namespace MeetingRoomSystem.Web.ViewModels.Rooms
{
    public class TimelineBlock
    {
        public string Left { get; init; } = "0";
        public string Width { get; init; } = "0";
        public string Text { get; init; } = string.Empty;

        public static TimelineBlock Create(DateTime dayStart, DateTime start, DateTime end)
        {
            var left = (start - dayStart).TotalMinutes / 1440d * 100d;
            var width = (end - start).TotalMinutes / 1440d * 100d;
            var endText = (end - dayStart).TotalMinutes >= 1440
                ? "24:00"
                : end.ToString("HH:mm", CultureInfo.InvariantCulture);

            return new TimelineBlock
            {
                Left = left.ToString("0.###", CultureInfo.InvariantCulture),
                Width = width.ToString("0.###", CultureInfo.InvariantCulture),
                Text = $"{start.ToString("HH:mm", CultureInfo.InvariantCulture)}–{endText}",
            };
        }
    }

    public record SimilarRoomVM(PublicRoomDto Room, RoomRatingDto? Rating);

    public class RoomDetailsVM
    {
        public PublicRoomDto Room { get; set; } = null!;
        public bool IsAuthenticated { get; set; }
        public bool IsHourly { get; set; }

        public DateTime Date { get; set; }
        public DateTime? EndDate { get; set; }
        public TimeSpan? From { get; set; }
        public TimeSpan? To { get; set; }

        public List<TimelineBlock> Busy { get; set; } = new();
        public TimelineBlock? Selected { get; set; }

        public decimal? PricePerHour { get; set; }
        public decimal? PricePerMonth { get; set; }
        public decimal? EstimatedTotal { get; set; }

        // Rəylər
        public RoomRatingDto? Rating { get; set; }
        public PagedResultDto<PublicReviewDto> Reviews { get; set; } = new(new List<PublicReviewDto>(), 1, 10, 0);
        public ReviewEligibilityDto? Eligibility { get; set; }

        // Eyni kateqoriyadan oxşar otaqlar
        public List<SimilarRoomVM> Similar { get; set; } = new();
    }
}
