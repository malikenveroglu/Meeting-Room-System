using Microsoft.AspNetCore.Identity;

namespace MeetingRoomSystem.Modules.Identity.Entities
{
    public sealed class AppUser : IdentityUser
    {
        public string Name { get; set; } = null!;
        public string Surname { get; set; } = null!;
        public string? Company { get; set; }
        public string? AvatarUrl { get; set; }
        public bool IsDeleted { get; set; }

    }
}
