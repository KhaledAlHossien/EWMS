using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionAcceptanceService : SupervisionRepositoryBase, ISupervisionAcceptanceService
    {
        public SupervisionAcceptanceService(DataContext context) : base(context) { }

        public async Task<Dictionary<int, SupervisionAcceptanceDto>> GetDtosAsync(IReadOnlyCollection<int> ids)
        {
            var rows = await _context.SupervisionAcceptances.AsNoTracking().Where(a => ids.Contains(a.DocumentId))
                .Select(a => new
                {
                    a.DocumentId,
                    ContractId = a.Document.ContractId!.Value,
                    IsFinal = a.Document.Kind == SupervisionDocumentKind.FinalAcceptance,
                    Dto = new SupervisionAcceptanceDto
                    {
                        CommitteeDocumentId = a.CommitteeDocumentId,
                        CommitteeNumber = a.CommitteeDocument.PaperNumber ?? a.CommitteeDocument.Number,
                        CommitteeDate = a.CommitteeDocument.DocumentDate,
                        CommitteeStatus = (int)a.CommitteeDocument.Status,
                        InspectionDate = a.InspectionDate,
                        Result = (int)a.Result,
                        CommitteeNotes = a.CommitteeNotes,
                        WarrantyStart = a.WarrantyStart,
                        WarrantyEnd = a.WarrantyEnd,
                        WarrantyMonths = a.Document.Contract!.WarrantyMonths,
                        ContractorSignerName = a.ContractorSignerName,
                        OwnerDelegateName = a.OwnerDelegateName,
                        ClaimNumber = a.ClaimNumber,
                        ClaimDate = a.ClaimDate,
                        Currency = (int)a.Document.Contract!.Currency
                    }
                })
                .ToListAsync();

            var ended = await MilestonesAsync(rows.Select(r => r.ContractId), SupervisionDocumentKind.EndOfWorks);
            var provisional = await MilestonesAsync(rows.Where(r => r.IsFinal).Select(r => r.ContractId), SupervisionDocumentKind.ProvisionalAcceptance);
            var deductions = await _context.SupervisionApprovals.Where(a => a.DeductionAmount != null && ids.Contains(a.DocumentId)).GroupBy(a => a.DocumentId)
                .Select(g => new { g.Key, Total = g.Sum(a => a.DeductionAmount!.Value) }).ToDictionaryAsync(g => g.Key, g => g.Total);
            foreach (var row in rows)
            {
                if (ended.TryGetValue(row.ContractId, out var end)) (row.Dto.EndOfWorksNumber, row.Dto.EndOfWorksDate) = (end.Number, end.Date);
                if (row.IsFinal && provisional.TryGetValue(row.ContractId, out var first)) (row.Dto.ProvisionalNumber, row.Dto.ProvisionalDate) = (first.Number, first.Date);
                row.Dto.DeductionsTotal = deductions.GetValueOrDefault(row.DocumentId);
            }
            return rows.ToDictionary(r => r.DocumentId, r => r.Dto);
        }

        private IQueryable<SupervisionDocument> Committees(int contractId, SupervisionDocumentKind committee) =>
            _context.SupervisionDocuments.Where(d => d.ContractId == contractId && d.Kind == committee && d.Status != SupervisionDocumentStatus.Cancelled);

        public Task<int?> GetCommitteeAsync(int contractId, SupervisionDocumentKind committee) =>
            Committees(contractId, committee)
                .OrderByDescending(d => d.Status == SupervisionDocumentStatus.Archived)
                .ThenByDescending(d => d.Status == SupervisionDocumentStatus.PendingSignatures)
                .ThenByDescending(d => d.Id)
                .Select(d => (int?)d.Id).FirstOrDefaultAsync();

        public Task<bool> IsCommitteeAsync(int documentId, int contractId, SupervisionDocumentKind committee) =>
            Committees(contractId, committee).AnyAsync(d => d.Id == documentId);

        public Task<DateTime?> GetProvisionalDateAsync(int contractId) =>
            _context.SupervisionDocuments.Where(d => d.ContractId == contractId && d.Kind == SupervisionDocumentKind.ProvisionalAcceptance
                    && d.Status == SupervisionDocumentStatus.Archived && d.EffectiveDate != null)
                .Select(d => d.EffectiveDate).FirstOrDefaultAsync();

        public async Task<Dictionary<SupervisionDocumentKind, DateTime>> GetAcceptedDatesAsync(int contractId) =>
            (await _context.SupervisionDocuments.AsNoTracking()
                .Where(d => d.ContractId == contractId && (d.Kind == SupervisionDocumentKind.ProvisionalAcceptance || d.Kind == SupervisionDocumentKind.FinalAcceptance)
                    && d.Status == SupervisionDocumentStatus.Archived && d.EffectiveDate != null)
                .Select(d => new { d.Kind, Date = d.EffectiveDate!.Value }).ToListAsync())
            .GroupBy(d => d.Kind).ToDictionary(g => g.Key, g => g.Max(d => d.Date));

        public async Task<List<SupervisionProgressRow>> GetProgressAsync(int contractId, IReadOnlyCollection<SupervisionDocumentKind> kinds) =>
            (await _context.SupervisionDocuments.AsNoTracking()
                .Where(d => d.ContractId == contractId && kinds.Contains(d.Kind) && d.Status != SupervisionDocumentStatus.Cancelled)
                .OrderBy(d => d.Id)
                .Select(d => new
                {
                    d.Id, d.Kind, d.Number, d.Status, d.DocumentDate, d.EffectiveDate,
                    Signatures = d.Approvals.Count(a => a.Kind != SupervisionApprovalKind.PaperName),
                    Signed = d.Approvals.Count(a => a.Decision == SupervisionApprovalDecision.Approved || a.Decision == SupervisionApprovalDecision.ApprovedWithNotes)
                })
                .ToListAsync())
            .Select(d => new SupervisionProgressRow(d.Id, d.Kind, d.Number, d.Status, d.DocumentDate, d.EffectiveDate != null, d.Signatures, d.Signed))
            .ToList();

        public Task<List<SupervisionDependantRow>> GetUnarchivedAsync(int contractId, int exceptId) =>
            _context.SupervisionDocuments.AsNoTracking()
                .Where(d => d.ContractId == contractId && d.Id != exceptId && d.Status != SupervisionDocumentStatus.Archived && d.Status != SupervisionDocumentStatus.Cancelled)
                .OrderBy(d => d.Id).Select(d => new SupervisionDependantRow(d.Kind, d.Number)).ToListAsync();
    }
}
