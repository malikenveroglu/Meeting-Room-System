namespace MeetingRoomSystem.Modules.Booking.Entities
{
    public record SeatInfo(string Label, int RowIndex, int Number, SeatCategory Category);

    public static class SeatLayout
    {
        public const string DefaultLayoutKey = "theater";
        public const int MinCapacity = 10;
        public const int MaxCapacity = 400;
        public const int MaxRows = 24;

        public static int[] Rows(int capacity)
        {
            if (capacity < MinCapacity) capacity = MinCapacity;
            if (capacity > MaxCapacity) capacity = MaxCapacity;

            var rowCount = Math.Clamp((int)Math.Round(capacity / 15.0), 2, MaxRows);

            var weights = new double[rowCount];
            double sum = 0;
            for (var i = 0; i < rowCount; i++)
            {
                weights[i] = 1 + 0.9 * i / (rowCount - 1);
                sum += weights[i];
            }

            var counts = new int[rowCount];
            var fractions = new double[rowCount];
            var assigned = 0;
            for (var i = 0; i < rowCount; i++)
            {
                var exact = capacity * weights[i] / sum;
                counts[i] = (int)Math.Floor(exact);
                fractions[i] = exact - counts[i];
                assigned += counts[i];
            }

            var remaining = capacity - assigned;
            var order = Enumerable.Range(0, rowCount)
                .OrderByDescending(i => fractions[i])
                .ThenByDescending(i => i)
                .Take(remaining)
                .ToList();
            foreach (var i in order) counts[i]++;

            return counts;
        }

        public static char RowLetter(int rowIndex) => (char)('A' + rowIndex);

        public static string Label(int rowIndex, int number) => $"{RowLetter(rowIndex)}{number}";

        public static string DefaultRowCategories(int rowCount)
        {
            var vip = Math.Max(1, (int)Math.Round(rowCount * 0.25, MidpointRounding.AwayFromZero));
            var premium = Math.Max(1, (int)Math.Round(rowCount * 0.375, MidpointRounding.AwayFromZero));
            if (vip + premium >= rowCount) premium = Math.Max(0, rowCount - vip - 1);

            return new string('V', vip) + new string('P', premium) + new string('S', rowCount - vip - premium);
        }

        public static bool IsValidRowCategories(string? value, int rowCount) =>
            !string.IsNullOrEmpty(value) && value.Length == rowCount && value.All(c => c == 'V' || c == 'P' || c == 'S');

        public static SeatCategory CategoryOf(char c) => c switch
        {
            'V' => SeatCategory.Vip,
            'P' => SeatCategory.Premium,
            _ => SeatCategory.Standard,
        };

        public static string CategoryName(SeatCategory category) => category switch
        {
            SeatCategory.Vip => "VIP",
            SeatCategory.Premium => "Premium",
            _ => "Standart",
        };

        public static IEnumerable<SeatInfo> All(int capacity, string rowCategories)
        {
            var rows = Rows(capacity);
            for (var r = 0; r < rows.Length; r++)
            {
                var category = CategoryOf(r < rowCategories.Length ? rowCategories[r] : 'S');
                for (var n = 1; n <= rows[r]; n++)
                    yield return new SeatInfo(Label(r, n), r, n, category);
            }
        }

        public static SeatInfo? Find(int capacity, string rowCategories, string? label)
        {
            if (string.IsNullOrWhiteSpace(label) || label.Length < 2 || label.Length > 4) return null;

            var letter = char.ToUpperInvariant(label[0]);
            if (letter < 'A' || letter > 'Z') return null;
            if (!int.TryParse(label.AsSpan(1), out var number) || number < 1) return null;

            var rows = Rows(capacity);
            var rowIndex = letter - 'A';
            if (rowIndex >= rows.Length || number > rows[rowIndex]) return null;

            var category = CategoryOf(rowIndex < rowCategories.Length ? rowCategories[rowIndex] : 'S');
            return new SeatInfo(Label(rowIndex, number), rowIndex, number, category);
        }

        public static decimal PriceOf(Event e, SeatCategory category) => category switch
        {
            SeatCategory.Vip => e.VipPrice,
            SeatCategory.Premium => e.PremiumPrice,
            _ => e.StandardPrice,
        };
    }
}
