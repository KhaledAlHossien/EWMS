using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionPriceMatchService : SupervisionRepositoryBase, ISupervisionPriceMatchService
    {
        public SupervisionPriceMatchService(DataContext context) : base(context) { }

        public Task<SupervisionPriceMatch?> GetWithLinesAsync(int documentId) =>
            _context.SupervisionPriceMatches.Include(m => m.Lines).Include(m => m.QuantityReport).FirstOrDefaultAsync(m => m.DocumentId == documentId);

        public async Task<Dictionary<int, SupervisionPriceMatchDto>> GetDtosAsync(IReadOnlyCollection<int> ids)
        {
            var rows = await _context.SupervisionPriceMatches.AsNoTracking().Where(m => ids.Contains(m.DocumentId))
                .Select(m => new
                {
                    m.DocumentId,
                    ContractId = m.Document.ContractId!.Value,
                    Dto = new SupervisionPriceMatchDto
                    {
                        QuantityReportId = m.QuantityReportId,
                        QuantityReportKind = (int)m.QuantityReport.Document.Kind,
                        QuantityReportNumber = m.QuantityReport.Document.PaperNumber ?? m.QuantityReport.Document.Number,
                        QuantityReportDate = m.QuantityReport.Document.DocumentDate,
                        MeasuredTo = m.QuantityReport.PeriodTo,
                        QuantityReportArchived = m.QuantityReport.Document.Status == SupervisionDocumentStatus.Archived,
                        StatementsCount = m.StatementsCount,
                        FinalStatementNumber = m.FinalStatementNumber,
                        FinalStatementDate = m.FinalStatementDate,
                        Currency = (int)m.Document.Contract!.Currency
                    }
                })
                .ToListAsync();
            var matches = rows.ToDictionary(m => m.DocumentId, m => m.Dto);
            var ended = await MilestonesAsync(rows.Select(m => m.ContractId), SupervisionDocumentKind.EndOfWorks);
            foreach (var row in rows)
                if (ended.TryGetValue(row.ContractId, out var end)) (row.Dto.EndOfWorksNumber, row.Dto.EndOfWorksDate) = (end.Number, end.Date);

            // الخلاصة باستعلام واحد لكل الصفحة
            var totals = await _context.SupervisionPriceMatchLines.Where(l => ids.Contains(l.MatchId)).GroupBy(l => l.MatchId)
                .Select(g => new
                {
                    MatchId = g.Key,
                    Lines = g.Count(),
                    Differences = g.Count(l => l.ApprovedQuantity != l.StatementsQuantity),
                    Approved = g.Sum(l => Math.Round(l.ApprovedQuantity * l.UnitPrice, 2)),
                    Statements = g.Sum(l => Math.Round(l.StatementsQuantity * l.UnitPrice, 2)),
                    Deduct = g.Sum(l => l.StatementsQuantity > l.ApprovedQuantity ? Math.Round((l.StatementsQuantity - l.ApprovedQuantity) * l.UnitPrice, 2) : 0),
                    Add = g.Sum(l => l.ApprovedQuantity > l.StatementsQuantity ? Math.Round((l.ApprovedQuantity - l.StatementsQuantity) * l.UnitPrice, 2) : 0)
                })
                .ToListAsync();
            foreach (var total in totals)
            {
                if (!matches.TryGetValue(total.MatchId, out var dto)) continue;
                (dto.LinesCount, dto.DifferencesCount) = (total.Lines, total.Differences);
                (dto.ApprovedTotal, dto.StatementsTotal) = (total.Approved, total.Statements);
                (dto.ToDeduct, dto.ToAdd, dto.Net) = (total.Deduct, total.Add, total.Add - total.Deduct);
            }
            return matches;
        }

        public Task<List<SupervisionPriceMatchLineDto>> GetLinesAsync(int documentId) =>
            _context.SupervisionPriceMatchLines.AsNoTracking().Where(l => l.MatchId == documentId)
                .OrderBy(l => l.ContractItem.SortOrder).ThenBy(l => l.ContractItemId)
                .Select(l => new SupervisionPriceMatchLineDto
                {
                    Id = l.Id,
                    ContractItemId = l.ContractItemId,
                    Code = l.ContractItem.Code,
                    Description = l.ContractItem.Description,
                    Unit = l.ContractItem.Unit,
                    StatementsQuantity = l.StatementsQuantity,
                    ApprovedQuantity = l.ApprovedQuantity,
                    UnitPrice = l.UnitPrice,
                    Note = l.Note
                })
                .ToListAsync();
    }
}
