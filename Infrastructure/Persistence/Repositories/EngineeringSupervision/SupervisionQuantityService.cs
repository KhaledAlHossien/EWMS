using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionQuantityService : SupervisionRepositoryBase, ISupervisionQuantityService
    {
        public SupervisionQuantityService(DataContext context) : base(context) { }

        public Task<SupervisionQuantityReport?> GetWithLinesAsync(int documentId) =>
            _context.SupervisionQuantityReports.Include(r => r.Lines).FirstOrDefaultAsync(r => r.DocumentId == documentId);

        private IQueryable<SupervisionQuantityReport> Archived(int contractId) =>
            _context.SupervisionQuantityReports.Where(r => r.Document.ContractId == contractId && r.Document.Status == SupervisionDocumentStatus.Archived);

        public Task<List<SupervisionQuantityReport>> GetArchivedAsync(int contractId) =>
            Archived(contractId).Include(r => r.Lines).ToListAsync();

        public async Task<Dictionary<int, SupervisionQuantityReportDto>> GetDtosAsync(IReadOnlyCollection<int> ids) =>
            (await _context.SupervisionQuantityReports.AsNoTracking().Where(r => ids.Contains(r.DocumentId))
                .Select(r => new
                {
                    r.DocumentId,
                    Dto = new SupervisionQuantityReportDto
                    {
                        StageNumber = r.StageNumber,
                        IsFinal = r.IsFinal,
                        IsCumulative = r.IsCumulative,
                        PeriodFrom = r.PeriodFrom,
                        PeriodTo = r.PeriodTo,
                        ProgressPercent = r.ProgressPercent,
                        MeasuredPercent = r.MeasuredPercent,
                        ExecutedValue = r.ExecutedValue,
                        LinesCount = r.Lines.Count
                    }
                })
                .ToListAsync())
            .ToDictionary(r => r.DocumentId, r => r.Dto);

        public Task<List<SupervisionQuantityLineDto>> GetLinesAsync(int documentId) =>
            _context.SupervisionQuantityLines.AsNoTracking().Where(l => l.ReportId == documentId)
                .OrderBy(l => l.ContractItem.SortOrder).ThenBy(l => l.ContractItemId)
                .Select(l => new SupervisionQuantityLineDto
                {
                    Id = l.Id,
                    ContractItemId = l.ContractItemId,
                    Code = l.ContractItem.Code,
                    Description = l.ContractItem.Description,
                    Unit = l.ContractItem.Unit,
                    ContractQuantity = l.ContractItem.Quantity,
                    ExecutionQuantity = l.ExecutionQuantity,
                    SupervisionQuantity = l.SupervisionQuantity,
                    ContractorQuantity = l.ContractorQuantity,
                    Note = l.Note
                })
                .ToListAsync();

        public async Task<List<SupervisionMeasuredRow>> GetMeasuredAsync(int contractId) =>
            (await _context.SupervisionQuantityLines.AsNoTracking()
                .Where(l => l.Report.Document.ContractId == contractId && l.Report.Document.Status == SupervisionDocumentStatus.Archived)
                .Select(l => new { l.ReportId, l.Report.PeriodTo, l.Report.IsCumulative, l.ContractItemId, l.ExecutionQuantity, l.SupervisionQuantity })
                .ToListAsync())
            .Select(l => new SupervisionMeasuredRow(l.ReportId, l.PeriodTo, l.IsCumulative, l.ContractItemId, l.ExecutionQuantity, l.SupervisionQuantity))
            .ToList();

        public async Task<List<SupervisionReportPeriodRow>> GetPeriodsAsync(int contractId) =>
            (await Archived(contractId).AsNoTracking()
                .Select(r => new { r.DocumentId, r.Document.Number, r.PeriodFrom, r.PeriodTo, r.IsCumulative, r.IsFinal })
                .ToListAsync())
            .OrderBy(r => r.PeriodTo).ThenBy(r => r.DocumentId)
            .Select(r => new SupervisionReportPeriodRow(r.DocumentId, r.Number, r.PeriodFrom, r.PeriodTo, r.IsCumulative, r.IsFinal))
            .ToList();

        public Task<List<string>> GetMaterialReportsAsync(int documentId) =>
            _context.SupervisionMaterialReports.Where(m => m.QuantityReportId == documentId).Select(m => m.Document.Number).ToListAsync();
    }
}
