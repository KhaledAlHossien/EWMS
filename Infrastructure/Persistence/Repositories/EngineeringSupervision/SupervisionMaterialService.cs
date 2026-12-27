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

        private IQueryable<SupervisionDocument> EndOfWorks => _context.SupervisionDocuments
            .Where(d => d.Kind == SupervisionDocumentKind.EndOfWorks && d.Status == SupervisionDocumentStatus.Archived);

        public async Task<Dictionary<int, SupervisionMaterialReportDto>> GetDtosAsync(IReadOnlyCollection<int> ids) =>
            (await _context.SupervisionMaterialReports.AsNoTracking().Where(r => ids.Contains(r.DocumentId))
                .Select(r => new
                {
                    r.DocumentId,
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
                        QuantityReportDate = r.QuantityReport == null ? null : r.QuantityReport.Document.DocumentDate,
                        EndOfWorksNumber = EndOfWorks.Where(d => d.ContractId == r.Document.ContractId).Select(d => d.PaperNumber ?? d.Number).FirstOrDefault(),
                        EndOfWorksDate = EndOfWorks.Where(d => d.ContractId == r.Document.ContractId).Select(d => (DateTime?)d.DocumentDate).FirstOrDefault(),
                        LinesCount = r.Lines.Count,
                        DifferencesCount = r.Lines.Count(l => l.WithdrawnQuantity - l.ExecutedQuantity - l.ReturnedQuantity != 0),
                        DifferencesValue = r.Lines.Sum(l => Math.Round((l.WithdrawnQuantity - l.ExecutedQuantity - l.ReturnedQuantity) * (l.UnitPrice ?? 0), 2))
                    }
                })
                .ToListAsync())
            .ToDictionary(r => r.DocumentId, r => r.Dto);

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
