using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionChangeService : SupervisionRepositoryBase, ISupervisionChangeService
    {
        public SupervisionChangeService(DataContext context) : base(context) { }

        public async Task<Dictionary<int, SupervisionContractChangeDto>> GetDtosAsync(IReadOnlyCollection<int> ids)
        {
            var rows = await _context.SupervisionContractChanges.AsNoTracking().Where(c => ids.Contains(c.DocumentId)).Select(c => new
            {
                c.DocumentId,
                Dto = new SupervisionContractChangeDto
                {
                    Sequence = c.Sequence,
                    RequestedBy = (int)c.RequestedBy,
                    Reason = c.Reason,
                    ExceptionalDecision = c.ExceptionalDecision,
                    ExceptionalReason = c.ExceptionalReason,
                    Currency = (int)c.Document.Contract!.Currency,
                    ContractValue = c.Document.Contract.Value,
                    ValueBefore = c.ValueBefore,
                    ValueChange = c.ValueChange,
                    DurationBefore = c.DurationBefore,
                    ExtensionDays = c.ExtensionDays,
                    JustifiedDays = c.JustifiedDays,
                    // ما يُحسب منه الحد: SupervisionChangeSupport.Complete
                    Limit = new SupervisionChangeLimitDto
                    {
                        LimitPercent = c.Document.Contract.ChangeLimitPercent,
                        Increases = c.IncreasesAfter,
                        Decreases = c.DecreasesAfter
                    }
                }
            }).ToListAsync();
            if (rows.Count == 0) return [];

            var lines = await _context.SupervisionContractChangeLines.Where(l => ids.Contains(l.ChangeId)).GroupBy(l => l.ChangeId)
                .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
            var justified = (await _context.SupervisionAttachments
                .Where(a => a.DocumentId != null && ids.Contains(a.DocumentId.Value) && a.Kind == SupervisionAttachmentKind.Justification)
                .Select(a => a.DocumentId!.Value).Distinct().ToListAsync()).ToHashSet();
            var annexes = await _context.SupervisionDocuments.AsNoTracking().Where(d => d.ChangeDocumentId != null && ids.Contains(d.ChangeDocumentId.Value))
                .Select(d => new { Order = d.ChangeDocumentId!.Value, d.Id, d.Number, d.DocumentDate, d.Status }).ToDictionaryAsync(d => d.Order);
            foreach (var row in rows)
            {
                var dto = row.Dto;
                dto.LinesCount = lines.GetValueOrDefault(row.DocumentId);
                dto.HasJustification = justified.Contains(row.DocumentId);
                // مطابق لـ SupervisionChangeRules.ChangesContract
                dto.NeedsJustification = dto.LinesCount > 0 || dto.ValueChange != 0 || dto.ExtensionDays != 0;
                if (annexes.GetValueOrDefault(row.DocumentId) is not { } annex) continue;
                dto.Annex = new SupervisionDocumentPickDto
                {
                    Id = annex.Id,
                    Number = annex.Number,
                    Kind = (int)SupervisionDocumentKind.ContractAnnex,
                    KindName = SupervisionRules.Name(SupervisionDocumentKind.ContractAnnex),
                    DocumentDate = annex.DocumentDate,
                    Status = (int)annex.Status,
                    StatusName = SupervisionRules.Name(annex.Status)
                };
            }
            return rows.ToDictionary(r => r.DocumentId, r => r.Dto);
        }

        public async Task<int> GetLastSequenceAsync(int contractId) =>
            await _context.SupervisionContractChanges.Where(c => c.Document.ContractId == contractId).MaxAsync(c => c.Sequence) ?? 0;

        public Task<bool> HasJustificationAsync(int documentId) =>
            _context.SupervisionAttachments.AnyAsync(a => a.DocumentId == documentId && a.Kind == SupervisionAttachmentKind.Justification);

        public Task<SupervisionDependantRow?> GetSettlementAsync(int contractId, bool withPriceMatch) =>
            _context.SupervisionDocuments.AsNoTracking()
                .Where(d => d.ContractId == contractId && (d.Status == SupervisionDocumentStatus.PendingSignatures || d.Status == SupervisionDocumentStatus.Archived)
                    && (d.Kind == SupervisionDocumentKind.PenaltyLetter || (withPriceMatch && d.Kind == SupervisionDocumentKind.PriceMatch)))
                .OrderBy(d => d.Kind).ThenBy(d => d.Id).Select(d => new SupervisionDependantRow(d.Kind, d.Number)).FirstOrDefaultAsync();

        public Task<List<string>> GetUndecidedAsync(int contractId) =>
            _context.SupervisionDocuments.AsNoTracking()
                .Where(d => d.ContractId == contractId && d.Kind == SupervisionDocumentKind.ChangeOrder
                    && d.Status != SupervisionDocumentStatus.Archived && d.Status != SupervisionDocumentStatus.Cancelled)
                .OrderBy(d => d.Id).Select(d => d.Number).ToListAsync();

        public Task<int> GetExtensionAsync(int contractId, DateTime until, int exceptId)
        {
            var day = until.Date;
            return _context.SupervisionContractChanges
                .Where(c => c.Document.ContractId == contractId && c.DocumentId != exceptId && c.Document.Status == SupervisionDocumentStatus.Archived && c.Document.EffectiveDate <= day)
                .SumAsync(c => c.ExtensionDays);
        }

        public Task<List<string>> GetWithoutAnnexAsync(int contractId) =>
            _context.SupervisionContractChanges.AsNoTracking()
                .Where(c => c.Document.ContractId == contractId && c.Document.Status == SupervisionDocumentStatus.Archived
                    && (c.ValueChange != 0 || c.ExtensionDays != 0 || c.Lines.Any())
                    && !_context.SupervisionDocuments.Any(d => d.ChangeDocumentId == c.DocumentId && d.Status == SupervisionDocumentStatus.Archived))
                .OrderBy(c => c.Sequence).Select(c => c.Document.Number).ToListAsync();
    }
}
