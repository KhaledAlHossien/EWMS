using Application.DTOs.Response.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Contracts
{
    /// <summary>ما تغيّر في عقد قيد الإعداد، لتفاصيل سجل النشاط</summary>
    public static class SupervisionContractChanges
    {
        public static SupervisionChanges Between(SupervisionContractDto before, SupervisionContractDto after) => new SupervisionChanges()
            .Add("المقاول", before.ContractorName, after.ContractorName)
            .Add("رقم العقد", before.Number, after.Number)
            .Add("الموضوع", before.Title, after.Title)
            .AddLong("نطاق العمل", before.Scope, after.Scope)
            .Add("العملة", before.CurrencyName, after.CurrencyName)
            .Add("سعر الصرف", before.UsdToSypRate, after.UsdToSypRate)
            .Add("القيمة", before.Value, after.Value)
            .Add("المدة بالأيام", (int?)before.DurationDays, after.DurationDays)
            .Add("الغرامة اليومية %", (decimal?)before.Terms.DailyPenaltyPercent, after.Terms.DailyPenaltyPercent)
            .Add("مضاعفة الغرامة كل (يوم)", before.Terms.PenaltyDoublesEveryDays, after.Terms.PenaltyDoublesEveryDays)
            .Add("سقف الغرامة %", (decimal?)before.Terms.PenaltyCapPercent, after.Terms.PenaltyCapPercent)
            .Add("أقصى تأخير (يوم)", before.Terms.MaxDelayDays, after.Terms.MaxDelayDays)
            .Add("التأمين النهائي %", (decimal?)before.Terms.FinalGuaranteePercent, after.Terms.FinalGuaranteePercent)
            .Add("المحتجز %", (decimal?)before.Terms.RetentionPercent, after.Terms.RetentionPercent)
            .Add("حد أوامر التغيير %", (decimal?)before.Terms.ChangeLimitPercent, after.Terms.ChangeLimitPercent)
            .Add("الضمان (شهر)", (int?)before.Terms.WarrantyMonths, after.Terms.WarrantyMonths)
            .AddLong("شروط الدفع", before.PaymentTerms, after.PaymentTerms)
            .Add("البنود", null, Items(before.Items, after.Items));

        /// <summary>«أُضيف 3، حُذف 1، عُدّل 2 (المجموع 120)» أو null إن لم تتغيّر</summary>
        private static string? Items(List<SupervisionContractItemDto> before, List<SupervisionContractItemDto> after)
        {
            var old = before.ToDictionary(i => i.Id);
            var added = after.Count(i => !old.ContainsKey(i.Id));
            var removed = before.Count - (after.Count - added);
            var edited = after.Count(i => old.TryGetValue(i.Id, out var o)
                && (o.Code, o.Description, o.Unit, o.Quantity, o.UnitPrice) != (i.Code, i.Description, i.Unit, i.Quantity, i.UnitPrice));
            if (added + removed + edited == 0) return null;
            var parts = new[] { (added, "أُضيف"), (removed, "حُذف"), (edited, "عُدّل") }.Where(p => p.Item1 > 0).Select(p => $"{p.Item2} {p.Item1}");
            return $"{string.Join("، ", parts)} (المجموع {SupervisionChanges.Number(after.Sum(i => i.Total))})";
        }
    }
}
