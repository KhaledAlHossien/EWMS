using Domain.Entities.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Penalties
{
    /// <summary>
    /// حساب غرامة التأخير كما في كتاب قسم العقود: الأيام التقويمية عدا أيام الجمعة والأيام المبررة، بالنسبة اليومية حتى السقف، من
    /// الأكبر بين قيمة العقد ومجموع الكشوف النهائية. والمدة والقيمة والأيام المبررة كما صارت بأوامر التغيير المعتمدة.
    /// </summary>
    public static class SupervisionPenaltyRules
    {
        private const string NotCommenced = "لم تُسجَّل مباشرة هذا العقد — لا مدة يُحسب منها التأخير";
        private const string NoDaysLeft = "كل أيام التأخير مبررة أو أيام جمعة — لا غرامة";
        private const string NoTerms = "شروط العقد بلا غرامة تأخير (نسبتها اليومية أو سقفها صفر)";

        /// <summary>ما يمنع كتاب غرامة للعقد أياً كان ما يُكتب فيه (null = لا مانع). عقد مفسوخ لم تُسجَّل نهايته تُكتب في الكتاب</summary>
        public static string? CreateProblem(SupervisionContract contract)
        {
            if (SupervisionRules.PlannedEnd(contract.CommencementDate, contract.CurrentDurationDays) is not DateTime from) return NotCommenced;
            if (contract.ActualEndDate is DateTime to)
            {
                if (to <= from) return NoDelay(from, to);
                if (EffectiveDays((to - from).Days, Fridays(from, to), contract.JustifiedDays) <= 0) return NoDaysLeft;
            }
            return contract.DailyPenaltyPercent > 0 && contract.PenaltyCapPercent > 0 ? null : NoTerms;
        }

        private static string NoDelay(DateTime from, DateTime to) =>
            $"لا تأخير في هذا العقد: انتهت أعماله في {to:yyyy/MM/dd} والإنجاز التعاقدي {from:yyyy/MM/dd}";

        /// <summary>يملأ أرقام الكتاب من العقد وما كُتب فيه (مجموع الكشوف)</summary>
        /// <param name="typedEnd">آخر يوم في التأخير لعقد مفسوخ لم يُسجَّل انتهاء أعماله؛ يُهمل لغيره</param>
        public static void Calculate(SupervisionPenalty penalty, SupervisionContract contract, DateTime? typedEnd)
        {
            var from = SupervisionRules.PlannedEnd(contract.CommencementDate, contract.CurrentDurationDays)
                ?? throw new InvalidOperationException(NotCommenced);
            var to = contract.ActualEndDate ?? typedEnd?.Date
                ?? throw new InvalidOperationException("العقد مفسوخ ولم يُسجَّل انتهاء أعماله — اكتب آخر يوم في التأخير");
            if (to <= from) throw new InvalidOperationException(NoDelay(from, to));

            var calendar = (to - from).Days;
            var fridays = Fridays(from, to);
            var days = EffectiveDays(calendar, fridays, contract.JustifiedDays);
            if (days <= 0) throw new InvalidOperationException(NoDaysLeft);

            (penalty.DelayFrom, penalty.DelayTo) = (from, to);
            (penalty.CalendarDays, penalty.FridayDays, penalty.JustifiedDays) = (calendar, fridays, contract.JustifiedDays);
            (penalty.DailyPercent, penalty.DoublesEveryDays, penalty.CapPercent) = (contract.DailyPenaltyPercent, contract.PenaltyDoublesEveryDays, contract.PenaltyCapPercent);
            penalty.AppliedPercent = Percent(days, penalty.DailyPercent, penalty.DoublesEveryDays, penalty.CapPercent);
            if (penalty.AppliedPercent == 0) throw new InvalidOperationException(NoTerms);
            penalty.ContractValue = contract.CurrentValue;
            penalty.BaseAmount = Math.Max(contract.CurrentValue, penalty.StatementsTotal ?? 0);
            penalty.Amount = AmountOf(penalty.BaseAmount, penalty.AppliedPercent);
        }

        /// <summary>غرامة مقدّرة لتأخير لم يُكتب له كتاب بعد: من قيمة العقد وحدها</summary>
        public static (int CalendarDays, int FridayDays, decimal Percent, decimal Amount) Estimate(DateTime from, DateTime to, int justified,
            decimal daily, int? doublesEvery, decimal cap, decimal value)
        {
            var calendar = (to.Date - from.Date).Days;
            var fridays = Fridays(from, to);
            var percent = Percent(EffectiveDays(calendar, fridays, justified), daily, doublesEvery, cap);
            return (calendar, fridays, percent, AmountOf(value, percent));
        }

        private static decimal AmountOf(decimal of, decimal percent) => Math.Round(of * percent / 100m, 2, MidpointRounding.AwayFromZero);

        /// <summary>أيام الجمعة بعد يوم الإنجاز التعاقدي حتى آخر يوم في التأخير</summary>
        public static int Fridays(DateTime after, DateTime to)
        {
            // أول جمعة بعد اليوم نفسه: من 1 إلى 7 أيام
            var first = ((int)DayOfWeek.Friday - (int)after.DayOfWeek + 6) % 7 + 1;
            var days = (to.Date - after.Date).Days;
            return days < first ? 0 : (days - first) / 7 + 1;
        }

        /// <summary>
        /// مجموع النسبة عن أيام التأخير حتى السقف. حين تتضاعف كل عدد من الأيام: نسبتها في الفترة الأولى، ثم ضعفها في الثانية، ثم
        /// أربعة أضعافها…
        /// </summary>
        public static decimal Percent(int days, decimal daily, int? doublesEvery, decimal cap)
        {
            var total = 0m;
            for (var rate = daily; days > 0 && rate > 0 && total < cap; rate *= 2)
            {
                var period = doublesEvery is > 0 and var every ? Math.Min(days, every) : days;
                total += period * rate;
                days -= period;
            }
            return Math.Min(total, cap);
        }

        /// <summary>تأخير عقد لم تنتهِ أعماله بلغت غرامته سقفها اليوم: لا يزيدها التأخير بعده، فيُنظر في إنذار مقاوله</summary>
        public static bool ReachedCap(DateTime plannedEnd, DateTime until, int justified, decimal daily, int? doublesEvery, decimal cap) =>
            cap > 0 && until.Date > plannedEnd.Date && Estimate(plannedEnd, until, justified, daily, doublesEvery, cap, 0).Percent == cap;

        public static int EffectiveDays(int calendar, int fridays, int justified) => calendar - fridays - justified;
    }
}
