using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.ViewModels.Profiles;

namespace MeetingRoomSystem.Web.ViewModels.Events
{
    public class EventsIndexVM
    {
        public List<EventCardDto> Upcoming { get; set; } = new();
        public List<EventCardDto> Past { get; set; } = new();
        public bool IsAuthenticated { get; set; }
        public bool LoadFailed { get; set; }
    }

    public class EventCardVM
    {
        public EventCardDto Event { get; set; } = null!;
        public bool IsAuthenticated { get; set; }
    }

    public class HomeEventsVM
    {
        public List<EventCardDto> Items { get; set; } = new();
        public bool IsAuthenticated { get; set; }
    }

    public class EventDetailsVM
    {
        public EventDetailsDto Event { get; set; } = null!;
        public bool IsAuthenticated { get; set; }
        public bool IsAdmin { get; set; }
    }

    public class EventSeatsVM
    {
        public EventSeatMapDto Map { get; set; } = null!;
        public string FullName { get; set; } = string.Empty;
    }

    public class EventCheckoutVM
    {
        public EventOrderDto Order { get; set; } = null!;
        public int SecondsLeft { get; set; }
    }

    public class EventDoneVM
    {
        public EventOrderDto Order { get; set; } = null!;
    }

    public class ProfileTicketsVM : ProfileTabVM
    {
        public List<EventTicketDto> Upcoming { get; set; } = new();
        public List<EventTicketDto> Past { get; set; } = new();
        public long OpenOrderId { get; set; }
        public bool LoadFailed { get; set; }
    }
}
