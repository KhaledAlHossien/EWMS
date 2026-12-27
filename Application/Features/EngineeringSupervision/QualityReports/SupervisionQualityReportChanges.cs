using System.Globalization;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;

namespace Application.Features.EngineeringSupervision.QualityReports
{
    /// <summary>ما تغيّر في تقرير لجنة الجودة لسجل النشاط (وقوائمه في ملخص SupervisionVisitResultsWriter)</summary>
    public static class SupervisionQualityReportChanges
    {
        public static SupervisionChanges Between(SupervisionQualityReportDto before, SupervisionQualityReportDto after) =>
            SupervisionDocumentChanges.Between(before.Document, after.Document)
                .Add("زيارة اللجنة", Time(before.VisitedAt), Time(after.VisitedAt))
                .Add("المراجع", SupervisionQualityReportRules.Names(before.CheckedReferences), SupervisionQualityReportRules.Names(after.CheckedReferences))
                .AddLong("التوصيات", before.Recommendations, after.Recommendations);

        private static string Time(DateTime value) => value.ToString("yyyy/MM/dd HH:mm", CultureInfo.InvariantCulture);
    }
}
