using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Evaluations
{
    /// <summary>ما تتشاركه عمليات بطاقات التقييم</summary>
    public class SupervisionEvaluationSupport
    {
        private readonly ISupervisionEvaluationService _service;
        private readonly ISupervisionDocumentService _headers;
        private readonly SupervisionDocumentSupport _documents;

        public SupervisionEvaluationSupport(ISupervisionEvaluationService service, ISupervisionDocumentService headers, SupervisionDocumentSupport documents)
        {
            _service = service;
            _headers = headers;
            _documents = documents;
        }

        /// <summary>بطاقة محفوظة تُحمَّل بعلاماتها (GetWithScoresAsync) قبل التطبيق</summary>
        public async Task ApplyAsync(SupervisionEvaluationFormDto dto, SupervisionDocument document)
        {
            SupervisionDocumentSupport.ApplyHeader(document, dto);
            var evaluation = document.Evaluation!;
            evaluation.SiteEngineerName = SupervisionRules.Clean(dto.SiteEngineerName);
            evaluation.SupervisingEngineerName = SupervisionRules.Clean(dto.SupervisingEngineerName);
            evaluation.Recommendation = (SupervisionEvaluationRecommendation)dto.Recommendation;
            if (dto.Scores != null)
                SupervisionEvaluationRules.Write(evaluation, dto.Scores, (await _service.GetCriteriaAsync()).Select(c => c.Id).ToHashSet());
        }

        // ════════════════════ الـ DTO ════════════════════

        private static void Complete(SupervisionEvaluationDto dto)
        {
            dto.RecommendationName = SupervisionRules.Name((SupervisionEvaluationRecommendation)dto.Recommendation);
            // ما أُرسل للتوقيع اكتملت بنوده يومها: بند أُضيف إلى البطاقة بعده لا ينقصه
            if (!SupervisionDocumentRules.IsEditable((SupervisionDocumentStatus)dto.Document.Status)) dto.CriteriaCount = dto.ScoredCount;
            dto.MaxTotal = dto.CriteriaCount * SupervisionEvaluationRules.MaxScore;
            if (dto.ScoredCount == 0 || dto.ScoredCount < dto.CriteriaCount) return;
            dto.Percent = SupervisionEvaluationRules.Percent(dto.Total, dto.CriteriaCount);
            var grade = SupervisionEvaluationRules.Grade(dto.Percent.Value);
            (dto.Grade, dto.GradeName) = ((int)grade, SupervisionRules.Name(grade));
        }

        public async Task<List<SupervisionEvaluationDto>> ListAsync(IReadOnlyList<SupervisionDocumentDto> headers, Viewer viewer)
        {
            var items = SupervisionDocumentSupport.Join(headers, await _service.GetDtosAsync(headers.Select(h => h.Id).ToList()), viewer);
            items.ForEach(Complete);
            return items;
        }

        public async Task<SupervisionEvaluationDto> DetailAsync(int id, Viewer viewer)
        {
            var header = await _documents.HeaderAsync(id, viewer);
            var dto = (await _service.GetDtosAsync([id])).GetValueOrDefault(id) ?? throw SupervisionDocumentSupport.NotFound(SupervisionDocumentKind.ContractorEvaluation);
            dto.Document = header;
            Complete(dto);
            var editable = SupervisionDocumentRules.IsEditable((SupervisionDocumentStatus)header.Status);
            dto.Axes = SupervisionEvaluationRules.Axes((await _service.GetCriteriaAsync(id)).Where(c => editable || c.Score != null));
            if (editable && await _headers.GetOtherAsync(header.Contract!.Id, SupervisionDocumentKind.ContractorEvaluation, id) is { } other)
                header.Warnings.Add($"للعقد بطاقة تقييم أخرى: {other.Number} ({SupervisionRules.Name(other.Status)})");
            return dto;
        }
    }
}
