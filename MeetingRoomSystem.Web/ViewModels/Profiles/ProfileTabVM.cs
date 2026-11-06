namespace MeetingRoomSystem.Web.ViewModels.Profiles
{
    public class ProfileTabVM
    {
        public string FullName { get; set; } = string.Empty;
        public string Initials { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? HeaderCompany { get; set; }
        public string ActiveTab { get; set; } = "overview";

        public void FillHeader(string name, string surname, string email, string? company, string activeTab)
        {
            FullName = $"{name} {surname}".Trim();
            Initials = BuildInitials(name, surname);
            Email = email;
            HeaderCompany = company;
            ActiveTab = activeTab;
        }

        private static string BuildInitials(string name, string surname)
        {
            var a = string.IsNullOrWhiteSpace(name) ? "" : name.Trim()[..1];
            var b = string.IsNullOrWhiteSpace(surname) ? "" : surname.Trim()[..1];
            var s = (a + b).ToUpperInvariant();
            return s.Length == 0 ? "?" : s;
        }
    }
}
