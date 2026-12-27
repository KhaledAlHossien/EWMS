using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;

namespace Application.Features.EngineeringSupervision.Quantities
{
    /// <summary>ما تغيّر في محضر حصر لسجل النشاط؛ والبنود بأعدادها لا واحداً واحداً</summary>
    public static class SupervisionQuantityChanges
    {
        public static SupervisionChanges Between(SupervisionQuantityReportDto before, SupervisionQuantityReportDto after) =>
            SupervisionDocumentChanges.Between(before.Document, after.Document)
                .Add("رقم التقرير المرحلي", before.StageNumber, after.StageNumber)
                .Add("المحضر", TypeName(before.IsFinal), TypeName(after.IsFinal))
                .Add("كمياته", BasisName(before.IsCumulative), BasisName(after.IsCumulative))
                .Add("من تاريخ", before.PeriodFrom, after.PeriodFrom)
                .Add("إلى تاريخ", before.PeriodTo, after.PeriodTo)
                .Add("نسبة الإنجاز المكتوبة", before.ProgressPercent, after.ProgressPercent)
                .AddRows("البنود", before.Lines.ToDictionary(l => l.ContractItemId, Values), after.Lines.ToDictionary(l => l.ContractItemId, Values));

        private static (decimal?, decimal?, decimal?, decimal?, string?) Values(SupervisionQuantityLineDto line) =>
            (line.ExecutionQuantity, line.SupervisionQuantity, line.SurveyQuantity, line.ContractorQuantity, line.Note);

        private static string TypeName(bool isFinal) => isFinal ? "نهائي" : "مرحلي";

        private static string BasisName(bool isCumulative) => isCumulative ? "تراكمية من بداية العقد" : "كميات الفترة وحدها";
    }
}
