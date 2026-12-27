using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;

namespace Application.Features.EngineeringSupervision.Evaluations
{
    /// <summary>ما تغيّر في بطاقة تقييم لسجل النشاط</summary>
    public static class SupervisionEvaluationChanges
    {
        public static SupervisionChanges Between(SupervisionEvaluationDto before, SupervisionEvaluationDto after) =>
            SupervisionDocumentChanges.Between(before.Document, after.Document)
                .Add("مهندس الموقع", before.SiteEngineerName, after.SiteEngineerName)
                .Add("المهندس المشرف", before.SupervisingEngineerName, after.SupervisingEngineerName)
                .Add("التوصية", before.RecommendationName, after.RecommendationName)
                .AddRows("علامات البنود", Scores(before), Scores(after))
                .Add("المجموع", before.Total, after.Total);

        private static Dictionary<int, int?> Scores(SupervisionEvaluationDto dto) =>
            dto.Axes.SelectMany(a => a.Criteria).Where(c => c.Score != null).ToDictionary(c => c.Id, c => c.Score);
    }
}
