namespace MeetingRoomSystem.Modules.Booking.Entities
{
    public record CoworkingPlan(int Months, decimal Price, string Label);

    public static class CoworkingSubscriptions
    {
        public const string TitlePrefix = "Coworking abunəliyi";

        public const int MaxStartOffsetDays = 60;

        public static readonly IReadOnlyList<CoworkingPlan> Plans = new List<CoworkingPlan>
        {
            new(1, 50m, "1 ay"),
            new(6, 200m, "6 ay"),
            new(12, 450m, "12 ay"),
        };

        public static CoworkingPlan? Find(int months) => Plans.FirstOrDefault(p => p.Months == months);

        public static CoworkingPlan? PlanOf(Booking booking) =>
            Plans.FirstOrDefault(p => BuildTitle(p) == booking.Title);

        public static string BuildTitle(CoworkingPlan plan) => $"{TitlePrefix} · {plan.Label}";

        public static bool IsSubscription(Booking booking) =>
            booking.Type == BookingType.Monthly
            && booking.Title.StartsWith(TitlePrefix, StringComparison.Ordinal);
    }
}
