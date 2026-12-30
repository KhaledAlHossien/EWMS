using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    /// <summary>استعلام صغير لكل مؤشر أو مجموعة منها، بلا ترتيب؛ الحد والفلاتر تُطبَّق في كلٍّ منها</summary>
    public class SupervisionIndicatorService : SupervisionRepositoryBase, ISupervisionIndicatorService
    {
        public SupervisionIndicatorService(DataContext context) : base(context) { }

        // ════════════════════ الحد والفلاتر ════════════════════

        /// <summary>عمليات الحد بفلاتره عدا المقاول: للعمليات نفسها يعني من قدّم فيها عرضاً، ولعروضها صاحب العرض</summary>
        private IQueryable<SupervisionTender> Tenders(SupervisionIndicatorScope s)
        {
            var query = _context.SupervisionTenders.AsNoTracking();
            if (s.BranchId is int branch) query = query.Where(t => t.Project.BranchId == branch);
            if (s.ProjectId is int project) query = query.Where(t => t.ProjectId == project);
            if (s.Path is { } path) query = query.Where(t => t.Path == path);
            if (s.RequestingParty is string party) query = query.Where(t => t.RequestingParty == party);
            return query;
        }

        private IQueryable<SupervisionContract> Contracts(SupervisionIndicatorScope s)
        {
            var query = _context.SupervisionContracts.AsNoTracking();
            if (s.BranchId is int branch) query = query.Where(c => c.Project.BranchId == branch);
            if (s.ProjectId is int project) query = query.Where(c => c.ProjectId == project);
            if (s.ContractorId is int contractor) query = query.Where(c => c.ContractorId == contractor);
            if (s.Path is { } path) query = query.Where(c => c.Tender != null && c.Tender.Path == path);
            if (s.RequestingParty is string party) query = query.Where(c => c.Tender != null && c.Tender.RequestingParty == party);
            return query;
        }

        private IQueryable<SupervisionBid> Bids(SupervisionIndicatorScope s)
        {
            var query = _context.SupervisionBids.AsNoTracking();
            if (s.BranchId is int branch) query = query.Where(b => b.Tender.Project.BranchId == branch);
            if (s.ProjectId is int project) query = query.Where(b => b.Tender.ProjectId == project);
            if (s.ContractorId is int contractor) query = query.Where(b => b.ContractorId == contractor);
            if (s.Path is { } path) query = query.Where(b => b.Tender.Path == path);
            if (s.RequestingParty is string party) query = query.Where(b => b.Tender.RequestingParty == party);
            return query;
        }

        /// <summary>وثائق الحد؛ المقاول طرف عقدها، والمسار والجهة الطالبة لعمليتها أو لعملية عقدها</summary>
        private IQueryable<SupervisionDocument> Documents(SupervisionIndicatorScope s)
        {
            var query = _context.SupervisionDocuments.AsNoTracking();
            if (s.BranchId is int branch) query = query.Where(d => d.BranchId == branch);
            if (s.ProjectId is int project) query = query.Where(d => d.ProjectId == project);
            if (s.ContractorId is int contractor)
                query = query.Where(d => (d.Contract != null && d.Contract.ContractorId == contractor) || (d.Award != null && d.Award.Bid.ContractorId == contractor));
            if (s.Path is { } path)
                query = query.Where(d => (d.Tender != null && d.Tender.Path == path) || (d.Contract != null && d.Contract.Tender != null && d.Contract.Tender.Path == path));
            if (s.RequestingParty is string party)
                query = query.Where(d => (d.Tender != null && d.Tender.RequestingParty == party) || (d.Contract != null && d.Contract.Tender != null && d.Contract.Tender.RequestingParty == party));
            return query;
        }

        // ════════════════════ العمليات والعروض ════════════════════

        public Task<List<SupervisionTenderIndicatorRow>> GetTendersAsync(SupervisionIndicatorScope s)
        {
            var query = Tenders(s).Where(t => (t.OpensAt >= s.From && t.OpensAt < s.Until)
                || (t.PreviousTenderId != null && t.CreatedAt >= s.From && t.CreatedAt < s.Until)
                || ((t.Status == SupervisionTenderStatus.Failed || t.Status == SupervisionTenderStatus.Cancelled) && t.StatusSince >= s.From && t.StatusSince < s.Until));
            if (s.ContractorId is int contractor) query = query.Where(t => t.Bids.Any(b => b.ContractorId == contractor));
            return query.Select(t => new SupervisionTenderIndicatorRow(t.Path, t.Status, t.StatusSince, t.ClosingCause, t.CreatedAt, t.OpensAt,
                t.PreviousTender == null ? null : t.PreviousTender.Path)).ToListAsync();
        }

        public Task<List<SupervisionBidIndicatorRow>> GetBidsAsync(SupervisionIndicatorScope s) =>
            Bids(s).Where(b => b.ReceivedAt >= s.From && b.ReceivedAt < s.Until)
                .Select(b => new SupervisionBidIndicatorRow(b.ReceivedAt, b.Status, b.DocsScore != null, b.TechnicalScore != null)).ToListAsync();

        /// <summary>كتب الترسية المؤرشفة ضمن الحد؛ المقاول هو الفائز</summary>
        private IQueryable<SupervisionTenderAward> Awards(SupervisionIndicatorScope s)
        {
            var tenders = Tenders(s).Select(t => (int?)t.Id);
            var query = _context.SupervisionTenderAwards.AsNoTracking().Where(a => a.Document.Status == SupervisionDocumentStatus.Archived && tenders.Contains(a.Document.TenderId));
            return s.ContractorId is int contractor ? query.Where(a => a.Bid.ContractorId == contractor) : query;
        }

        public Task<List<SupervisionAwardIndicatorRow>> GetAwardsAsync(SupervisionIndicatorScope s) =>
            Awards(s).Where(a => a.Document.DocumentDate >= s.From && a.Document.DocumentDate < s.Until)
                .Select(a => new SupervisionAwardIndicatorRow(a.Document.DocumentDate, a.Document.Tender!.ClosesAt)).ToListAsync();

        // ════════════════════ العقود ════════════════════

        public async Task<List<SupervisionContractIndicatorRow>> GetContractsAsync(SupervisionIndicatorScope s, bool withEstimates, bool withSecrets)
        {
            var rows = await Contracts(s).Where(c => (c.ContractDate >= s.From && c.ContractDate < s.Until)
                    || (c.CertifiedDate >= s.From && c.CertifiedDate < s.Until)
                    || (c.CommencementDate >= s.From && c.CommencementDate < s.Until)
                    || ((c.Status == SupervisionContractStatus.Cancelled || c.Status == SupervisionContractStatus.Terminated) && c.StatusSince >= s.From && c.StatusSince < s.Until))
                .Select(c => new
                {
                    c.ContractorId, c.Status, c.StatusSince, c.Currency, c.Value, CurrentValue = c.Value + c.ChangesValue, c.ContractDate, c.CertifiedDate, c.CommencementDate, c.TenderId,
                    RequestedAt = c.Tender == null ? (DateTime?)null : c.Tender.CreatedAt,
                    SameCurrency = c.Tender != null && c.Tender.Currency == c.Currency,
                    Estimate = withEstimates && c.Tender != null ? c.Tender.EstimatedValue : null,
                    Secret = withSecrets && c.Tender != null ? c.Tender.SecretValue : null
                }).ToListAsync();

            var tenderIds = rows.Where(c => c.TenderId != null).Select(c => c.TenderId).Distinct().ToList();
            var awards = (await _context.SupervisionDocuments.AsNoTracking()
                    .Where(d => d.Kind == SupervisionDocumentKind.TenderAward && d.Status == SupervisionDocumentStatus.Archived && tenderIds.Contains(d.TenderId))
                    .Select(d => new { d.TenderId, d.DocumentDate }).ToListAsync())
                .GroupBy(d => d.TenderId!.Value).ToDictionary(g => g.Key, g => g.Max(d => d.DocumentDate));
            return rows.Select(c => new SupervisionContractIndicatorRow(c.ContractorId, c.Status, c.StatusSince, c.Currency, c.Value, c.CurrentValue, c.ContractDate, c.CertifiedDate, c.CommencementDate,
                c.RequestedAt, c.TenderId is int tender && awards.TryGetValue(tender, out var awarded) ? awarded : null,
                c.SameCurrency ? c.Estimate : null, c.SameCurrency ? c.Secret : null)).ToList();
        }

        // ════════════════════ التأمينات والغرامات ════════════════════

        /// <summary>كفالات العقود، وتأمينات العروض: كلٌّ باستعلامه</summary>
        private IEnumerable<IQueryable<SupervisionGuarantee>> Guarantees(SupervisionIndicatorScope s)
        {
            var contracts = Contracts(s).Select(c => (int?)c.Id);
            var bids = Bids(s).Select(b => (int?)b.Id);
            yield return _context.SupervisionGuarantees.AsNoTracking().Where(g => g.ContractId != null && contracts.Contains(g.ContractId));
            yield return _context.SupervisionGuarantees.AsNoTracking().Where(g => g.BidId != null && bids.Contains(g.BidId));
        }

        public async Task<List<SupervisionGuaranteeIndicatorRow>> GetGuaranteeDecisionsAsync(SupervisionIndicatorScope s)
        {
            List<SupervisionGuaranteeIndicatorRow> rows = [];
            foreach (var query in Guarantees(s))
                rows.AddRange(await query.Where(g => g.Status != SupervisionGuaranteeStatus.Held && g.DecisionDate >= s.From && g.DecisionDate < s.Until)
                    .Select(g => new SupervisionGuaranteeIndicatorRow(g.Status, g.DecisionDate!.Value, g.Currency, g.Amount)).ToListAsync());
            return rows;
        }

        public async Task<List<SupervisionHeldTotalRow>> GetHeldGuaranteesAsync(SupervisionIndicatorScope s, DateTime expiringUntil)
        {
            List<SupervisionHeldTotalRow> rows = [];
            foreach (var query in Guarantees(s))
                rows.AddRange(await query.Where(g => g.Status == SupervisionGuaranteeStatus.Held).GroupBy(g => new { g.Kind, g.Currency })
                    .Select(g => new SupervisionHeldTotalRow(g.Key.Kind, g.Key.Currency, g.Count(), g.Sum(x => x.Amount), g.Count(x => x.ExpiryDate <= expiringUntil))).ToListAsync());
            return rows.GroupBy(r => (r.Kind, r.Currency)).Select(g => new SupervisionHeldTotalRow(g.Key.Kind, g.Key.Currency, g.Sum(r => r.Count), g.Sum(r => r.Amount), g.Sum(r => r.Expiring))).ToList();
        }

        public Task<List<SupervisionChangeIndicatorRow>> GetChangesAsync(SupervisionIndicatorScope s)
        {
            var contracts = Contracts(s).Select(c => (int?)c.Id);
            return _context.SupervisionContractChanges.AsNoTracking()
                .Where(c => c.Document.Status == SupervisionDocumentStatus.Archived && c.Document.DocumentDate >= s.From && c.Document.DocumentDate < s.Until && contracts.Contains(c.Document.ContractId))
                .Select(c => new SupervisionChangeIndicatorRow(c.Document.DocumentDate, c.RequestedBy, c.Document.Contract!.Currency, c.ValueChange, c.ExtensionDays, c.JustifiedDays)).ToListAsync();
        }

        public Task<List<SupervisionWarningIndicatorRow>> GetWarningsAsync(SupervisionIndicatorScope s)
        {
            var contracts = Contracts(s).Select(c => (int?)c.Id);
            return _context.SupervisionWarnings.AsNoTracking()
                .Where(w => w.Document.Status == SupervisionDocumentStatus.Archived && w.Document.DocumentDate >= s.From && w.Document.DocumentDate < s.Until && contracts.Contains(w.Document.ContractId))
                .Select(w => new SupervisionWarningIndicatorRow(w.Document.DocumentDate, w.Reason)).ToListAsync();
        }

        public Task<List<SupervisionChangeLimitRow>> GetChangedContractsAsync(SupervisionIndicatorScope s) => ChangedAsync(Contracts(s));

        public Task<List<SupervisionPenaltyIndicatorRow>> GetPenaltiesAsync(SupervisionIndicatorScope s)
        {
            var contracts = Contracts(s).Select(c => (int?)c.Id);
            return _context.SupervisionPenalties.AsNoTracking()
                .Where(p => p.Document.Status == SupervisionDocumentStatus.Archived && p.Document.DocumentDate >= s.From && p.Document.DocumentDate < s.Until && contracts.Contains(p.Document.ContractId))
                .Select(p => new SupervisionPenaltyIndicatorRow(p.Document.DocumentDate, p.Document.Contract!.Currency, p.Amount)).ToListAsync();
        }

        // ════════════════════ الوثائق والتظلمات ════════════════════

        public async Task<List<SupervisionDocumentCountRow>> GetDocumentsAsync(SupervisionIndicatorScope s, DateTime split)
        {
            List<SupervisionDocumentCountRow> rows = [];
            foreach (var (from, until, current) in new[] { (s.From, split, false), (split, s.Until, true) })
                rows.AddRange(await Documents(s).Where(d => d.Status == SupervisionDocumentStatus.Archived && d.DocumentDate >= from && d.DocumentDate < until)
                    .GroupBy(d => new { d.Kind, d.Source }).Select(g => new SupervisionDocumentCountRow(g.Key.Kind, g.Key.Source, current, g.Count())).ToListAsync());
            return rows;
        }

        public Task<List<SupervisionComplaintIndicatorRow>> GetComplaintsAsync(SupervisionIndicatorScope s)
        {
            var tenders = Tenders(s).Select(t => t.Id);
            var query = _context.SupervisionComplaints.AsNoTracking().Where(c => tenders.Contains(c.TenderId)
                && (c.Decision == SupervisionComplaintDecision.Pending || (c.FiledAt >= s.From && c.FiledAt < s.Until) || (c.DecidedAt >= s.From && c.DecidedAt < s.Until)));
            if (s.ContractorId is int contractor) query = query.Where(c => c.ContractorId == contractor);
            return query.Select(c => new SupervisionComplaintIndicatorRow(c.FiledAt, c.Decision, c.DecidedAt)).ToListAsync();
        }

        public async Task<SupervisionReturnsRow> GetReturnsAsync(SupervisionIndicatorScope s, DateTime from, DateTime until)
        {
            var logs = _context.SupervisionActivityLogs.AsNoTracking().Where(l => l.EntityType == SupervisionEntityType.Document && l.CreatedAt >= from && l.CreatedAt < until);
            if (s.BranchId is int branch) logs = logs.Where(l => l.BranchId == branch);
            if (s.ProjectId is int project) logs = logs.Where(l => l.ProjectId == project);
            if (s.Path != null || s.ContractorId != null || s.RequestingParty != null)
            {
                var documents = Documents(s).Select(d => d.Id);
                logs = logs.Where(l => documents.Contains(l.EntityId));
            }
            var submitted = await logs.Where(l => l.Action == SupervisionLogAction.Submitted).Select(l => l.EntityId).Distinct().ToListAsync();
            var rejected = await logs.Where(l => l.Action == SupervisionLogAction.Rejected).Select(l => l.EntityId).Distinct().ToListAsync();
            return new SupervisionReturnsRow(submitted.Count, submitted.Intersect(rejected).Count());
        }

        // ════════════════════ سجل المقاولين ════════════════════

        public Task<List<SupervisionContractorCountRow>> GetContractorsAsync() =>
            _context.SupervisionContractors.AsNoTracking().GroupBy(c => new { c.Status, c.Specialty })
                .Select(g => new SupervisionContractorCountRow(g.Key.Status, g.Key.Specialty, g.Count())).ToListAsync();

        public Task<List<DateTime>> GetNewContractorsAsync(DateTime from, DateTime until) =>
            _context.SupervisionContractors.AsNoTracking().Where(c => c.CreatedAt >= from && c.CreatedAt < until).Select(c => c.CreatedAt).ToListAsync();
    }
}
