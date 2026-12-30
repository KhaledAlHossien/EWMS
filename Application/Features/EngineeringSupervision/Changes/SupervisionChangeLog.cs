using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Changes
{
    /// <summary>نص أمر التغيير في سجل النشاط: أثره عند إضافته واعتماده، وما تغيّر فيه عند تعديله</summary>
    public static class SupervisionChangeLog
    {
        public static SupervisionChanges Between(SupervisionContractChangeDto before, SupervisionContractChangeDto after) =>
            SupervisionDocumentChanges.Between(before.Document, after.Document)
                .Add("جهة الطلب", before.RequestedByName, after.RequestedByName)
                .AddLong("سبب التغيير", before.Reason, after.Reason)
                .Add("أثره على القيمة", (decimal?)before.ValueChange, after.ValueChange)
                .Add("تمديد المدة (يوم)", (int?)before.ExtensionDays, after.ExtensionDays)
                .Add("الأيام المبررة", (int?)before.JustifiedDays, after.JustifiedDays)
                .Add("القرار الاستثنائي", before.ExceptionalDecision, after.ExceptionalDecision)
                .AddLong("تعليل القرار الاستثنائي", before.ExceptionalReason, after.ExceptionalReason)
                .AddRows("البنود", Rows(before), Rows(after));

        private static Dictionary<string, (decimal, decimal, string?)> Rows(SupervisionContractChangeDto change) =>
            change.Lines.Select((l, i) => (Key: l.IsNew ? $"new-{l.BoqItemId}-{l.Code}-{l.Description}" : $"{l.ContractItemId}", Line: l))
                .GroupBy(l => l.Key).ToDictionary(g => g.Key, g => (g.Sum(l => l.Line.QuantityChange), g.Max(l => l.Line.UnitPrice), g.First().Line.PriceReason));

        /// <summary>«الأثر: +1,200,000 ليرة سورية، تمديد 30 يوماً»</summary>
        public static string Effect(SupervisionChangeCalculationDto change) =>
            "الأثر: " + EffectText(change.ValueChange, change.Lines.Count > 0, change.ExtensionDays, change.JustifiedDays, change.CurrencyName);

        public static string EffectText(SupervisionContractChange change, SupervisionCurrency currency) =>
            EffectText(change.ValueChange, change.Lines.Count > 0, change.ExtensionDays, change.JustifiedDays, SupervisionRules.Name(currency));

        public static string EffectText(decimal value, bool hasLines, int extension, int justified, string currency)
        {
            List<string> parts = [];
            if (value != 0) parts.Add($"{Signed(value)} {currency}");
            else if (hasLines) parts.Add("كميات بنود بلا أثر على القيمة");
            if (extension != 0) parts.Add($"{(extension > 0 ? "تمديد" : "تقصير")} {SupervisionRules.DaysText(Math.Abs(extension))}");
            if (justified > 0) parts.Add($"أيام مبررة: {justified}");
            return string.Join("، ", parts);
        }

        /// <summary>الإشارة قبل الرقم بمحرف اتجاه لاتيني، فلا تنقلب إلى آخره في النص العربي</summary>
        private static string Signed(decimal value) => $"\u200E{(value > 0 ? "+" : "-")}{SupervisionChanges.Number(Math.Abs(value))}";
    }
}
