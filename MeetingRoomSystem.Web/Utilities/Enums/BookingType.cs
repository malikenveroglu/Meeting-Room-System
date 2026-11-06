using System.ComponentModel.DataAnnotations;

namespace MeetingRoomSystem.Web.Utilities.Enums
{
    public enum BookingType
    {
        [Display(Name = "Saatlıq")] Hourly = 1,
        [Display(Name = "Aylıq")] Monthly = 2,
    }
}