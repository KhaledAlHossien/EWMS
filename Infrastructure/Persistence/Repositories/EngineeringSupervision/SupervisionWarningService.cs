using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionWarningService : SupervisionRepositoryBase, ISupervisionWarningService
    {
        public SupervisionWarningService(DataContext context) : base(context) { }

        public async Task<Dictionary<int, SupervisionWarningDto>> GetDtosAsync(IReadOnlyCollection<int> ids)
        {
            var rows = await _context.SupervisionWarnings.AsNoTracking().Where(w => ids.Contains(w.DocumentId)).Select(w => new
            {
                w.DocumentId,
                w.Document.ContractId,
                w.Document.DocumentDate,
                Dto = new SupervisionWarningDto { Reason = (int)w.Reason, RequiredAction = w.RequiredAction, Deadline = w.Deadline }
            }).ToListAsync();
            if (rows.Count == 0) return [];
            var contracts = rows.Select(r => r.ContractId).Distinct().ToList();
            var approved = (await _context.SupervisionDocuments.AsNoTracking()
                .Where(d => d.Kind == SupervisionDocumentKind.ContractorWarning && d.Status == SupervisionDocumentStatus.Archived && contracts.Contains(d.ContractId))
                .Select(d => new { d.Id, d.ContractId, d.DocumentDate }).ToListAsync()).ToLookup(d => d.ContractId);
            foreach (var row in rows)
                row.Dto.Sequence = 1 + approved[row.ContractId].Count(d => d.Id != row.DocumentId
                    && (d.DocumentDate < row.DocumentDate || (d.DocumentDate == row.DocumentDate && d.Id < row.DocumentId)));
            return rows.ToDictionary(r => r.DocumentId, r => r.Dto);
        }

        public Task<List<SupervisionContractWarningRow>> GetForContractAsync(int contractId) =>
            _context.SupervisionWarnings.AsNoTracking()
                .Where(w => w.Document.ContractId == contractId && w.Document.Status != SupervisionDocumentStatus.Cancelled)
                .OrderBy(w => w.DocumentId)
                .Select(w => new SupervisionContractWarningRow(w.DocumentId, w.Document.Number, w.Document.Status, w.Reason, w.Deadline)).ToListAsync();

        public async Task<List<string>> GetExpiredGuaranteesAsync(int contractId, DateTime today)
        {
            var day = today.Date;
            return (await _context.SupervisionGuarantees.AsNoTracking()
                .Where(g => g.ContractId == contractId && g.Status == SupervisionGuaranteeStatus.Held && g.ExpiryDate < day)
                .OrderBy(g => g.ExpiryDate).Select(g => new { g.Kind, g.Number, g.ExpiryDate }).ToListAsync())
                .Select(g => $"{SupervisionRules.Name(g.Kind)}{(g.Number == null ? string.Empty : $" رقم {g.Number}")} ({g.ExpiryDate:yyyy/MM/dd})").ToList();
        }

        public Task<List<SupervisionContractorWarningRow>> GetForContractorsAsync(IReadOnlyCollection<int> contractorIds) =>
            _context.SupervisionWarnings.AsNoTracking()
                .Where(w => w.Document.Status == SupervisionDocumentStatus.Archived && contractorIds.Contains(w.Document.Contract!.ContractorId))
                .Select(w => new SupervisionContractorWarningRow(w.Document.Contract!.ContractorId, w.DocumentId, w.Document.DocumentDate, w.Reason)).ToListAsync();

        /// <summary>على عقد ما زال قائماً ومشروع جارٍ: بعد الفسخ أو الاستلام النهائي لا مهلة تُتابع</summary>
        private IQueryable<SupervisionWarning> Followed() => _context.SupervisionWarnings.AsNoTracking()
            .Where(w => w.Document.Status == SupervisionDocumentStatus.Archived
                && w.Document.Contract!.Status != SupervisionContractStatus.Terminated && w.Document.Contract.Status != SupervisionContractStatus.FinallyAccepted
                && (w.Document.Project!.Status == SupervisionProjectStatus.Running || w.Document.Project.Status == SupervisionProjectStatus.Suspended));

        private static Task<List<SupervisionWarningDeadlineRow>> RowsAsync(IQueryable<SupervisionWarning> warnings) => warnings
            .Select(w => new SupervisionWarningDeadlineRow(w.DocumentId, w.Document.Number, w.Reason, w.RequiredAction, w.Deadline, w.Document.ContractId!.Value, w.Document.Contract!.Number,
                w.Document.Contract.Title, w.Document.Contract.Contractor.Name, w.Document.BranchId, w.Document.Project!.FollowerUserId, w.Document.Project.Id, w.Document.Project.Code,
                w.Document.Project.Name)).ToListAsync();

        public Task<List<SupervisionWarningDeadlineRow>> GetOverdueRowsAsync(DateTime today)
        {
            var day = today.Date;
            return RowsAsync(Followed().Where(w => w.DeadlineNotifiedAt == null && w.Deadline < day));
        }

        public Task MarkDeadlineNotifiedAsync(int documentId, DateTime at) =>
            MarkAsync(_context.SupervisionWarnings.Where(w => w.DocumentId == documentId), w => w.DeadlineNotifiedAt = at);

        public Task<List<SupervisionWarningDeadlineRow>> GetDeadlinesAsync(int? branchId, DateTime from, DateTime to) =>
            RowsAsync(Followed().Where(w => w.Deadline >= from && w.Deadline <= to && (branchId == null || w.Document.BranchId == branchId)));
    }
}
