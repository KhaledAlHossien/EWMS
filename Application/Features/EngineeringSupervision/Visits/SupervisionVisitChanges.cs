using System.Globalization;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;

namespace Application.Features.EngineeringSupervision.Visits
{
    /// <summary>ما تغيّر في زيارة (خطتها ونتائجها) لسجل النشاط</summary>
    public static class SupervisionVisitChanges
    {
        public static SupervisionChanges Between(SupervisionVisitDto before, SupervisionVisitDto after) =>
            SupervisionDocumentChanges.Between(before.Document, after.Document)
                .Add("نوع الزيارة", before.VisitTypeName, after.VisitTypeName)
                .Add("الموعد", Time(before.PlannedAt), Time(after.PlannedAt))
                .Add("وقت الزيارة", Time(before.VisitedAt), Time(after.VisitedAt))
                .Add("ممثل الجهة المنفذة", before.ContractorRepresentative, after.ContractorRepresentative)
                .Add("مهندس الموقع", before.SiteEngineer, after.SiteEngineer)
                .AddLong("الأعمال الجارية", before.WorksInProgress, after.WorksInProgress)
                .Add("نسبة الإنجاز التقديرية", before.WorkProgressPercent, after.WorkProgressPercent)
                .AddLong("التوصيات", before.Recommendations, after.Recommendations)
                .Add("جهة الإحالة", before.ReferredTo, after.ReferredTo)
                .Add("الزيارة التالية", before.NextVisitDate, after.NextVisitDate);

        private static string? Time(DateTime? value) => value?.ToString("yyyy/MM/dd HH:mm", CultureInfo.InvariantCulture);
    }
}
