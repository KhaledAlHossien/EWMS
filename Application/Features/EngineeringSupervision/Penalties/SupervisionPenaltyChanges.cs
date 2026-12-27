using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;

namespace Application.Features.EngineeringSupervision.Penalties
{
    /// <summary>ما تغيّر في كتاب غرامة لسجل النشاط</summary>
    public static class SupervisionPenaltyChanges
    {
        public static SupervisionChanges Between(SupervisionPenaltyDto before, SupervisionPenaltyDto after) =>
            SupervisionDocumentChanges.Between(before.Document, after.Document)
                .Add("آخر يوم في التأخير", before.DelayTo, after.DelayTo)
                .Add("الأيام المبررة", before.JustifiedDays, after.JustifiedDays)
                .Add("مجموع الكشوف النهائية", before.StatementsTotal, after.StatementsTotal)
                .Add("النسبة المطبَّقة", before.AppliedPercent, after.AppliedPercent)
                .Add("الغرامة", before.Amount, after.Amount);
    }
}
