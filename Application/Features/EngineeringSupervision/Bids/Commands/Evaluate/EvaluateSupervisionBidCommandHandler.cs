using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Bids.Commands.Evaluate
{
    /// <summary>
    /// علامات مغلف عرض ما دامت جلسته لم تُرسل محضرها للتوقيع. النتيجة (مؤهل أو مستبعد، ناجح أو راسب) يحسبها الخادم، ويُعاد التقييم متى لزم.
    /// </summary>
    public class EvaluateSupervisionBidCommandHandler : IRequestHandler<EvaluateSupervisionBidCommand, SupervisionBidDto>
    {
        private readonly ISupervisionChecklistService _checklists;
        private readonly SupervisionBidSupport _support;
        private readonly ISupervisionRetry _retry;
        private readonly SupervisionKit _kit;

        public EvaluateSupervisionBidCommandHandler(ISupervisionChecklistService checklists, SupervisionBidSupport support, ISupervisionRetry retry, SupervisionKit kit)
        {
            _checklists = checklists;
            _support = support;
            _retry = retry;
            _kit = kit;
        }

        public Task<SupervisionBidDto> Handle(EvaluateSupervisionBidCommand request, CancellationToken ct) => _retry.RunAsync(() => EvaluateAsync(request), ct);

        private async Task<SupervisionBidDto> EvaluateAsync(EvaluateSupervisionBidCommand request)
        {
            var viewer = await _kit.ViewerAsync();
            var (dto, documents) = (request.Dto, request.Phase == SupervisionTenderPhase.Documents);
            var bid = await _support.LoadInPhaseAsync(request.Id, request.Phase, documents ? "تُقيَّم الوثائق" : "يُقيَّم المغلف الفني", viewer);
            var tender = bid.Tender;
            var criteria = tender.Criteria.Where(c => c.Phase == request.Phase).ToDictionary(c => c.Id);
            var committeeReason = SupervisionRules.Clean(dto.ExclusionReason);

            if (dto.Scores != null) ApplyScores(bid, dto.Scores, criteria);
            var scores = bid.Scores.Where(s => criteria.ContainsKey(s.CriterionId)).Select(s => (criteria[s.CriterionId], s.Score)).ToList();
            if (committeeReason == null && scores.Count < criteria.Count)
                throw new InvalidOperationException($"معايير بلا علامة: {criteria.Count - scores.Count} — تُقيَّم كلها، أو يُكتب سبب الاستبعاد");
            if (documents && dto.Answers != null)
                SupervisionBidSupport.ApplyAnswers(bid.Answers, dto.Answers, await _checklists.GetActiveItemIdsAsync(SupervisionChecklist.ContractorRequirements));

            decimal? total = scores.Count == 0 ? null : scores.Sum(s => s.Score);
            var guarantee = documents ? SupervisionTenderRules.GuaranteeProblem(tender.InitialGuaranteeAmount, tender.Currency, bid.Guarantees) : null;
            var reason = SupervisionTenderRules.FailureReason(scores, documents ? tender.DocsPassScore : tender.TechnicalPassScore ?? 0, committeeReason, guarantee);
            bid.ExclusionReason = reason == null ? null : SupervisionItemRules.Short(reason, 500);
            if (documents) (bid.DocsScore, bid.Status) = (total, reason == null ? SupervisionBidStatus.Qualified : SupervisionBidStatus.Excluded);
            else (bid.TechnicalScore, bid.Status) = (total, reason == null ? SupervisionBidStatus.TechnicallyPassed : SupervisionBidStatus.TechnicallyFailed);
            return await _support.SaveAsync(bid, dto.RowVersion, viewer, SupervisionLogAction.Edited, documents ? "قيّم وثائق" : "قيّم المغلف الفني من",
                $"العلامة: {(total == null ? "بلا" : SupervisionChanges.Number(total))}\nالنتيجة: {SupervisionRules.Name(bid.Status)}{(reason == null ? string.Empty : $" — {reason}")}");
        }

        private static void ApplyScores(SupervisionBid bid, List<SupervisionBidScoreFormDto> forms, IReadOnlyDictionary<int, SupervisionTenderCriterion> criteria)
        {
            var existing = bid.Scores.ToDictionary(s => s.CriterionId);
            HashSet<int> seen = [];
            foreach (var form in forms)
            {
                if (!criteria.TryGetValue(form.CriterionId, out var criterion)) throw new KeyNotFoundException("معيار غير موجود في هذه المرحلة — أعد تحميل الصفحة");
                if (!seen.Add(criterion.Id)) throw new InvalidOperationException($"معيار مكرر: {criterion.Title}");
                if (form.Score > criterion.MaxScore)
                    throw new InvalidOperationException($"علامة «{criterion.Title}» أكبر من القصوى ({SupervisionChanges.Number(criterion.MaxScore)})");
                if (!existing.TryGetValue(criterion.Id, out var score)) bid.Scores.Add(score = new SupervisionBidScore { CriterionId = criterion.Id });
                (score.Score, score.Note) = (form.Score, SupervisionRules.Clean(form.Note));
            }
        }
    }
}
