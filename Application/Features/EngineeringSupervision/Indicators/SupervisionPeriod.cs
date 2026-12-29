namespace Application.Features.EngineeringSupervision.Indicators
{
    /// <summary>فترة بأيامها الأول والأخير، كلاهما داخلها</summary>
    public readonly record struct SupervisionPeriod(DateTime From, DateTime To)
    {
        public const int MaxDays = 1830;
        public const string TooLong = "أطول فترة للمؤشرات خمس سنوات";

        /// <summary>أول لحظة بعدها</summary>
        public DateTime Until => To.Date.AddDays(1);
        public int Days => (To.Date - From.Date).Days + 1;

        public bool Contains(DateTime? date) => date >= From.Date && date < Until;

        public static SupervisionPeriod CurrentMonth(DateTime today)
        {
            var first = new DateTime(today.Year, today.Month, 1);
            return new(first, first.AddMonths(1).AddDays(-1));
        }

        /// <summary>التي قبلها مباشرة: العدد نفسه من الأشهر إن كانت من أشهر كاملة (شهر، ربع، سنة)، وإلا العدد نفسه من الأيام</summary>
        public SupervisionPeriod Previous()
        {
            var end = From.Date.AddDays(-1);
            if (From.Day != 1 || Until.Day != 1) return new(From.Date.AddDays(-Days), end);
            var months = (Until.Year - From.Year) * 12 + Until.Month - From.Month;
            return new(From.Date.AddMonths(-months), end);
        }
    }
}
