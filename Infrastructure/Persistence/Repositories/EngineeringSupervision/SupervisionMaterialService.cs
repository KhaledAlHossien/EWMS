using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionMaterialService : SupervisionRepositoryBase, ISupervisionMaterialService
    {
        public SupervisionMaterialService(DataContext context) : base(context) { }

        public Task<SupervisionMaterialReport?> GetWithLinesAsync(int documentId) =>
            _context.SupervisionMaterialReports.Include(r => r.Lines.OrderBy(l => l.SortOrder)).FirstOrDefaultAsync(r => r.DocumentId == documentId);

        public async Task<Dictionary<int, SupervisionMaterialReportDto>> GetDtosAsync(IReadOnlyCollection<int> ids)
        {
            var rows = await _context.SupervisionMaterialReports.AsNoTracking().Where(r => ids.Contains(r.DocumentId))
                .Select(r => new
                {
                    r.DocumentId,
                    ContractId = r.Document.ContractId!.Value,
                    Dto = new SupervisionMaterialReportDto
                    {
                        WarehouseName = r.WarehouseName,
                        ReceivedByName = r.ReceivedByName,
                        ReceivedDate = r.ReceivedDate,
                        WithdrawalReportNumber = r.WithdrawalReportNumber,
                        WithdrawalReportDate = r.WithdrawalReportDate,
                        ControlReportNumber = r.ControlReportNumber,
                        ControlReportDate = r.ControlReportDate,
                        QuantityReportId = r.QuantityReportId,
                        QuantityReportNumber = r.QuantityReport == null ? null : r.QuantityReport.Document.PaperNumber ?? r.QuantityReport.Document.Number,
                        QuantityReportDate = r.QuantityReport == null ? null : r.QuantityReport.Document.DocumentDate
                    }
                })
                .ToListAsync();

            var ended = await MilestonesAsync(rows.Select(r => r.ContractId), SupervisionDocumentKind.EndOfWorks);
            var totals = await _context.SupervisionMaterialLines.Where(l => ids.Contains(l.ReportId)).GroupBy(l => l.ReportId)
                .Select(g => new
                {
                    g.Key,
                    Lines = g.Count(),
                    Differences = g.Count(l => l.WithdrawnQuantity - l.ExecutedQuantity - l.ReturnedQuantity != 0),
                    Value = g.Sum(l => Math.Round((l.WithdrawnQuantity - l.ExecutedQuantity - l.ReturnedQuantity) * (l.UnitPrice ?? 0), 2))
                })
                .ToDictionaryAsync(g => g.Key);
            foreach (var row in rows)
            {
                if (ended.TryGetValue(row.ContractId, out var end)) (row.Dto.EndOfWorksNumber, row.Dto.EndOfWorksDate) = (end.Number, end.Date);
                if (totals.TryGetValue(row.DocumentId, out var total))
                    (row.Dto.LinesCount, row.Dto.DifferencesCount, row.Dto.DifferencesValue) = (total.Lines, total.Differences, total.Value);
            }
            return rows.ToDictionary(r => r.DocumentId, r => r.Dto);
        }

        public Task<List<SupervisionMaterialLineDto>> GetLinesAsync(int documentId) =>
            _context.SupervisionMaterialLines.AsNoTracking().Where(l => l.ReportId == documentId).OrderBy(l => l.SortOrder)
                .Select(l => new SupervisionMaterialLineDto
                {
                    Id = l.Id,
                    SortOrder = l.SortOrder,
                    MaterialCode = l.MaterialCode,
                    Material = l.Material,
                    Unit = l.Unit,
                    WithdrawnQuantity = l.WithdrawnQuantity,
                    ExecutedQuantity = l.ExecutedQuantity,
                    ReturnedQuantity = l.ReturnedQuantity,
                    UnitPrice = l.UnitPrice,
                    ProposedAction = l.ProposedAction
                })
                .ToListAsync();
    }
}
