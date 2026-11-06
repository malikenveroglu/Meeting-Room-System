namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment
{
    internal static class EquipmentAuditText
    {
        public static string Types(int flags)
        {
            var names = new List<string>();
            if ((flags & (1 << 0)) != 0) names.Add("Konfrans zalı");
            if ((flags & (1 << 1)) != 0) names.Add("Görüş otağı");
            if ((flags & (1 << 2)) != 0) names.Add("Ofis");
            if ((flags & (1 << 3)) != 0) names.Add("Coworking");
            return names.Count == 0 ? "—" : string.Join(", ", names);
        }

        public static string Tiers(int flags)
        {
            var names = new List<string>();
            if ((flags & (1 << 0)) != 0) names.Add("Standard");
            if ((flags & (1 << 1)) != 0) names.Add("Premium");
            if ((flags & (1 << 2)) != 0) names.Add("VIP");
            return names.Count == 0 ? "—" : string.Join(", ", names);
        }
    }
}
