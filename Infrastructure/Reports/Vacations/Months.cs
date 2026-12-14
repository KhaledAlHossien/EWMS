namespace Infrastructure.Reports.Vacations
{
    /// <summary>أسماء الأشهر كما تُكتب في سوريا (للتقارير)</summary>
    internal static class Months
    {
        public static readonly string[] Names =
            ["كانون الثاني", "شباط", "آذار", "نيسان", "أيار", "حزيران", "تموز", "آب", "أيلول", "تشرين الأول", "تشرين الثاني", "كانون الأول"];

        public static string Of(int year, int month) => $"{year}-{month:D2} ({Names[month - 1]})";
    }
}
