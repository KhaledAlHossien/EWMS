using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionEvaluationService : SupervisionRepositoryBase, ISupervisionEvaluationService
    {
        public SupervisionEvaluationService(DataContext context) : base(context) { }

        public Task<SupervisionEvaluation?> GetWithScoresAsync(int documentId) =>
            _context.SupervisionEvaluations.Include(e => e.Scores).FirstOrDefaultAsync(e => e.DocumentId == documentId);

        public Task<Dictionary<int, SupervisionEvaluationDto>> GetDtosAsync(IReadOnlyCollection<int> ids) =>
            _context.SupervisionEvaluations.AsNoTracking().Where(e => ids.Contains(e.DocumentId))
                .Select(e => new
                {
                    e.DocumentId,
                    Dto = new SupervisionEvaluationDto
                    {
                        SiteEngineerName = e.SiteEngineerName,
                        SupervisingEngineerName = e.SupervisingEngineerName,
                        Recommendation = (int)e.Recommendation,
                        ScoredCount = e.Scores.Count,
                        CriteriaCount = e.Scores.Count + _context.SupervisionEvaluationCriteria.Count(c => c.IsActive && !e.Scores.Any(s => s.CriterionId == c.Id)),
                        Total = e.Scores.Sum(s => s.Score)
                    }
                })
                .ToDictionaryAsync(e => e.DocumentId, e => e.Dto);

        public async Task<List<SupervisionCriterionRow>> GetCriteriaAsync(int? documentId = null)
        {
            var scores = documentId == null ? []
                : await _context.SupervisionEvaluationScores.AsNoTracking().Where(s => s.EvaluationId == documentId).ToDictionaryAsync(s => s.CriterionId, s => s.Score);
            var scored = scores.Keys.ToList();
            return (await _context.SupervisionEvaluationCriteria.AsNoTracking().Where(c => c.IsActive || scored.Contains(c.Id))
                    .OrderBy(c => c.SortOrder).ThenBy(c => c.Id).ToListAsync())
                .Select(c => new SupervisionCriterionRow(c.Id, c.AxisNumber, c.AxisTitle, c.Text, c.IsActive, scores.TryGetValue(c.Id, out var score) ? score : null))
                .ToList();
        }

        public async Task<List<SupervisionRatingRow>> GetRatingsAsync(IReadOnlyCollection<int> contractorIds) =>
            (await _context.SupervisionEvaluations.AsNoTracking()
                .Where(e => e.Document.Status == SupervisionDocumentStatus.Archived && contractorIds.Contains(e.Document.Contract!.ContractorId))
                .OrderBy(e => e.Document.DocumentDate).ThenBy(e => e.DocumentId)
                .Select(e => new
                {
                    e.Document.Contract!.ContractorId, e.Document.DocumentDate, e.Recommendation,
                    Total = e.Scores.Sum(s => s.Score), Criteria = e.Scores.Count
                })
                .ToListAsync())
            .Select(e => new SupervisionRatingRow(e.ContractorId, e.DocumentDate, e.Recommendation, e.Total, e.Criteria))
            .ToList();
    }
}
