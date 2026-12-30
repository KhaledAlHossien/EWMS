using Application.DTOs.Response.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Tenders
{
    /// <summary>ما تغيّر في طلب تعاقد لسجل النشاط. الكلفة التقديرية يُذكر أنها تغيّرت بلا رقمها: السجل يراه من لا يراها</summary>
    public static class SupervisionTenderChanges
    {
        public static SupervisionChanges Between(SupervisionTenderDto before, SupervisionTenderDto after) => new SupervisionChanges()
            .Add("الموضوع", before.Title, after.Title)
            .AddLong("نطاق الأعمال", before.Scope, after.Scope)
            .Add("المسار", before.PathName, after.PathName)
            .Add("الجهة الطالبة", before.RequestingParty, after.RequestingParty)
            .AddLong("المبررات", before.Justification, after.Justification)
            .Add("بند الموازنة", before.BudgetLine, after.BudgetLine)
            .Add("رقم حجز الاعتماد", before.ReservationNumber, after.ReservationNumber)
            .Add("مبلغ الحجز", before.ReservedAmount, after.ReservedAmount)
            .Add("العملة", before.CurrencyName, after.CurrencyName)
            .AddLong("الكلفة التقديرية", SupervisionChanges.Number(before.EstimatedValue), SupervisionChanges.Number(after.EstimatedValue))
            .Add("أقصى مدة للتنفيذ بالأيام", (int?)before.MaxDurationDays, after.MaxDurationDays)
            .Add("التأمين الأولي", (decimal?)before.InitialGuaranteeAmount, after.InitialGuaranteeAmount)
            .Add("التزام العارض بعرضه بالأيام", (int?)before.OfferValidityDays, after.OfferValidityDays)
            .AddTerms(before.Terms, after.Terms)
            .AddLong("شروط الدفع", before.PaymentTerms, after.PaymentTerms)
            .Add("جهة الاستفسار", before.InquiryContact, after.InquiryContact)
            .Add("حد نجاح الوثائق", (decimal?)before.DocsPassScore, after.DocsPassScore)
            .Add("حد النجاح الفني", before.TechnicalPassScore, after.TechnicalPassScore)
            .Add("وزن العلامة الفنية %", before.TechnicalWeightPercent, after.TechnicalWeightPercent)
            .AddLong("المعايير", Criteria(before), Criteria(after))
            .AddRows("البنود المطروحة", before.Items.ToDictionary(i => i.BoqItemId, i => i.Quantity), after.Items.ToDictionary(i => i.BoqItemId, i => i.Quantity));

        /// <summary>المعايير تُستبدل كلها مع كل حفظ، فتُقارن بنصوصها لا بأرقامها</summary>
        private static string Criteria(SupervisionTenderDto tender) =>
            string.Join("\n", tender.Criteria.Select(c => $"{c.Phase}|{c.Title}|{SupervisionChanges.Number(c.MaxScore)}|{c.IsMandatory}"));
    }
}
