using System.ComponentModel.DataAnnotations;

namespace MeetingRoomSystem.Web.Utilities.Enums
{
    public enum RoomType
    {
        [Display(Name = "Konfrans zalı")] ConferenceHall = 1,
        [Display(Name = "Görüş otağı")] MeetingRoom = 2,
        [Display(Name = "Ofis")] Office = 3,
        [Display(Name = "Coworking")] Coworking = 4,
    }
}