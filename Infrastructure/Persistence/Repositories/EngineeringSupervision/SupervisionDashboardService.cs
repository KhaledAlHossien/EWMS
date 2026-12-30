using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    /// <summary>استعلامات مسطّحة بلا ترتيب ولا أعداد مرتبطة: كلٌّ منها على جدول واحد وأسماء مشروعه، والفرز والحساب في الذاكرة</summary>
    public class SupervisionDashboardService : SupervisionRepositoryBase, ISupervisionDashboardService
    {
        private static readonly SupervisionProjectStatus[] OpenProjects = [SupervisionProjectStatus.Running, SupervisionProjectStatus.Suspended];
        private static readonly SupervisionTenderStatus[] ClosedTenders = [SupervisionTenderStatus.Contracted, SupervisionTenderStatus.Failed, SupervisionTenderStatus.Cancelled];
        private static readonly SupervisionDocumentKind[] TenderKinds = [SupervisionDocumentKind.TenderSession, SupervisionDocumentKind.TenderAward, SupervisionDocumentKind.AwardNotice];

        public SupervisionDashboardService(DataContext context) : base(context) { }

        private IQueryable<SupervisionTender> OpenTenders(int? branchId, int? projectId) => _context.SupervisionTenders.AsNoTracking()
            .Where(t => !ClosedTenders.Contains(t.Status) && OpenProjects.Contains(t.Project.Status)
                && (branchId == null || t.Project.BranchId == branchId) && (projectId == null || t.ProjectId == projectId));

        public async Task<List<SupervisionTenderStageRow>> GetOpenTendersAsync(int? branchId, int? projectId)
        {
            var rows = await OpenTenders(branchId, projectId).Select(t => new SupervisionTenderStageRow(t.Id, t.Project.BranchId, t.ProjectId, t.Project.Code, t.Project.Name, t.Project.Status,
                t.Number, t.Title, t.Path, t.Status, t.StatusSince, t.ClosesAt, t.OfferValidityDays, t.ObjectionEndsOn, t.AwardDeadline, t.ReadyAt, t.CreatedByUserId, string.Empty)).ToListAsync();
            var names = await UserNamesAsync(rows.Where(t => t.Status == SupervisionTenderStatus.Draft).Select(t => t.CreatedByUserId));
            return rows.Select(t => t.Status == SupervisionTenderStatus.Draft ? t with { CreatedByName = names[t.CreatedByUserId] } : t).ToList();
        }

        public async Task<List<SupervisionTenderPaperRow>> GetTenderPapersAsync(int? branchId, int? projectId)
        {
            var tenders = OpenTenders(branchId, projectId).Select(t => (int?)t.Id);
            var phases = await _context.SupervisionTenderSessions.AsNoTracking().Where(s => tenders.Contains(s.Document.TenderId))
                .Select(s => new { s.DocumentId, s.Phase }).ToDictionaryAsync(s => s.DocumentId, s => s.Phase);
            var papers = await _context.SupervisionDocuments.AsNoTracking().Where(d => TenderKinds.Contains(d.Kind) && tenders.Contains(d.TenderId))
                .Select(d => new { d.Id, d.TenderId, d.Kind, d.Number, d.Status, d.CreatedByUserId, d.SubmittedAt, d.UpdatedAt, d.CreatedAt }).ToListAsync();
            var names = await UserNamesAsync(papers.Select(d => d.CreatedByUserId));
            return papers.Select(d => new SupervisionTenderPaperRow(d.TenderId!.Value, d.Id, d.Kind, phases.TryGetValue(d.Id, out var phase) ? phase : null, d.Number, d.Status,
                d.CreatedByUserId, names[d.CreatedByUserId], d.SubmittedAt, d.UpdatedAt ?? d.CreatedAt)).ToList();
        }

        public Task<Dictionary<int, DateTime>> GetPendingComplaintsAsync(int? branchId, int? projectId)
        {
            var tenders = OpenTenders(branchId, projectId).Select(t => t.Id);
            return _context.SupervisionComplaints.AsNoTracking().Where(c => c.Decision == SupervisionComplaintDecision.Pending && tenders.Contains(c.TenderId))
                .GroupBy(c => c.TenderId).Select(g => new { g.Key, Oldest = g.Min(c => c.FiledAt) }).ToDictionaryAsync(g => g.Key, g => g.Oldest);
        }

        public Task<List<SupervisionContractStageRow>> GetContractsBeforeCommencementAsync(int? branchId, int? projectId) =>
            _context.SupervisionContracts.AsNoTracking()
                .Where(c => (c.Status == SupervisionContractStatus.Preparing || c.Status == SupervisionContractStatus.AwaitingCertification || c.Status == SupervisionContractStatus.AwaitingCommencement)
                    && OpenProjects.Contains(c.Project.Status) && (branchId == null || c.Project.BranchId == branchId) && (projectId == null || c.ProjectId == projectId))
                .Select(c => new SupervisionContractStageRow(c.Id, c.Project.BranchId, c.ProjectId, c.Project.Code, c.Project.Name, c.Project.Status, c.TenderId, c.Number, c.Title,
                    c.Contractor.Name, c.Status, c.StatusSince, c.ContractDate, c.CertifiedDate)).ToListAsync();

        private IQueryable<SupervisionDocument> Pending(int? branchId, int? projectId) => _context.SupervisionDocuments.AsNoTracking()
            .Where(d => d.Status == SupervisionDocumentStatus.PendingSignatures && (branchId == null || d.BranchId == branchId) && (projectId == null || d.ProjectId == projectId));

        public async Task<List<SupervisionWaitingDocumentRow>> GetPendingDocumentsAsync(int? branchId, int? projectId)
        {
            var documents = await Pending(branchId, projectId).Where(d => !TenderKinds.Contains(d.Kind)).Select(d => new
            {
                d.Id, d.BranchId, d.ProjectId, d.ContractId, d.Kind, d.Number, d.CreatedByUserId, d.SubmittedAt, d.UpdatedAt, d.CreatedAt
            }).ToListAsync();
            var projectIds = documents.Where(d => d.ProjectId != null).Select(d => d.ProjectId!.Value).Distinct().ToList();
            var projects = await _context.SupervisionProjects.AsNoTracking().Where(p => projectIds.Contains(p.Id)).Select(p => new { p.Id, p.Code, p.Name, p.Status }).ToDictionaryAsync(p => p.Id);
            var contractIds = documents.Where(d => d.ContractId != null).Select(d => d.ContractId!.Value).Distinct().ToList();
            var contractors = await _context.SupervisionContracts.AsNoTracking().Where(c => contractIds.Contains(c.Id)).Select(c => new { c.Id, c.Contractor.Name }).ToDictionaryAsync(c => c.Id, c => c.Name);
            var names = await UserNamesAsync(documents.Select(d => d.CreatedByUserId));
            return documents.Select(d =>
            {
                var project = d.ProjectId is int id ? projects.GetValueOrDefault(id) : null;
                return new SupervisionWaitingDocumentRow(d.Id, d.BranchId, d.ProjectId, project?.Code, project?.Name, project?.Status, d.ContractId,
                    d.ContractId is int contract ? contractors.GetValueOrDefault(contract) : null, d.Kind, d.Number, d.CreatedByUserId, names[d.CreatedByUserId], d.SubmittedAt, d.UpdatedAt ?? d.CreatedAt);
            }).ToList();
        }

        public async Task<List<SupervisionWaitingSignatureRow>> GetSignaturesAsync(int? branchId, int? projectId)
        {
            var documents = Pending(branchId, projectId).Select(d => d.Id);
            var signatures = await _context.SupervisionApprovals.AsNoTracking().Where(a => a.Kind != SupervisionApprovalKind.PaperName && documents.Contains(a.DocumentId))
                .Select(a => new { a.DocumentId, a.Kind, a.Role, a.UserId, a.Title, a.SortOrder, a.Decision, a.DecidedAt }).ToListAsync();
            var names = await UserNamesAsync(signatures.Where(a => a.UserId != null).Select(a => a.UserId!.Value));
            return signatures.Select(a => new SupervisionWaitingSignatureRow(a.DocumentId, a.Kind, a.Role, a.UserId, a.UserId is int user ? names[user] : null, a.Title, a.SortOrder,
                a.Decision == SupervisionApprovalDecision.Pending, a.DecidedAt)).ToList();
        }

        /// <summary>الأسماء باستعلامها: عمود الاسم بلا حدّ لطوله، فربطه بآلاف الأسطر يحجز ذاكرة كبيرة</summary>
        private Task<Dictionary<int, string>> UserNamesAsync(IEnumerable<int> userIds)
        {
            var ids = userIds.Distinct().ToList();
            return _context.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).Select(u => new { u.Id, u.FullName }).ToDictionaryAsync(u => u.Id, u => u.FullName);
        }

        public async Task<List<SupervisionCommitteeValidityRow>> GetOpeningCommitteesAsync(int? branchId) =>
            (await _context.SupervisionDocuments.AsNoTracking()
                .Where(d => (d.Kind == SupervisionDocumentKind.TechnicalOpeningCommittee || d.Kind == SupervisionDocumentKind.FinancialOpeningCommittee)
                    && d.Status == SupervisionDocumentStatus.Archived && d.ValidUntil != null && (branchId == null || d.BranchId == branchId))
                .Select(d => new SupervisionCommitteeValidityRow(d.Id, d.BranchId, d.Kind, d.Number, d.ValidUntil!.Value)).ToListAsync())
            .GroupBy(d => (d.BranchId, d.Kind)).Select(g => g.MaxBy(d => (d.ValidUntil, d.DocumentId))!).ToList();

        /// <summary>كفالات العقود ثم تأمينات العروض: استعلامان أخف من واحد يجمع طريقي الملكية. والأسماء بعدهما</summary>
        public async Task<List<SupervisionHeldGuaranteeRow>> GetHeldGuaranteesAsync(int? branchId, DateTime namedUntil)
        {
            var held = _context.SupervisionGuarantees.AsNoTracking().Where(g => g.Status == SupervisionGuaranteeStatus.Held);
            var rows = await held.Where(g => g.ContractId != null && (branchId == null || g.Contract!.Project.BranchId == branchId))
                .Select(g => new
                {
                    g.Id, g.Contract!.Project.BranchId, g.Contract.ProjectId, g.Contract.ContractorId, g.Kind, g.Form, g.Number, g.Amount, g.Currency, g.ExpiryDate,
                    Contract = (SupervisionContractStatus?)g.Contract.Status, Tender = (SupervisionTenderStatus?)null, Bid = (SupervisionBidStatus?)null
                }).ToListAsync();
            rows.AddRange(await held.Where(g => g.BidId != null && (branchId == null || g.Bid!.Tender.Project.BranchId == branchId))
                .Select(g => new
                {
                    g.Id, g.Bid!.Tender.Project.BranchId, g.Bid.Tender.ProjectId, g.Bid.ContractorId, g.Kind, g.Form, g.Number, g.Amount, g.Currency, g.ExpiryDate,
                    Contract = (SupervisionContractStatus?)null, Tender = (SupervisionTenderStatus?)g.Bid.Tender.Status, Bid = (SupervisionBidStatus?)g.Bid.Status
                }).ToListAsync());

            var named = rows.Where(g => g.ExpiryDate <= namedUntil).ToList();
            var (projectIds, contractorIds) = (named.Select(g => g.ProjectId).Distinct().ToList(), named.Select(g => g.ContractorId).Distinct().ToList());
            var projects = await _context.SupervisionProjects.AsNoTracking().Where(p => projectIds.Contains(p.Id)).Select(p => new { p.Id, p.Code, p.Name }).ToDictionaryAsync(p => p.Id);
            var contractors = await _context.SupervisionContractors.AsNoTracking().Where(c => contractorIds.Contains(c.Id)).Select(c => new { c.Id, c.Name }).ToDictionaryAsync(c => c.Id, c => c.Name);
            return rows.Select(g =>
            {
                var project = projects.GetValueOrDefault(g.ProjectId);
                return new SupervisionHeldGuaranteeRow(g.Id, g.BranchId, g.ProjectId, project?.Code ?? string.Empty, project?.Name ?? string.Empty,
                    contractors.GetValueOrDefault(g.ContractorId) ?? string.Empty, g.Kind, g.Form, g.Number, g.Amount, g.Currency, g.ExpiryDate, g.Contract, g.Tender, g.Bid);
            }).ToList();
        }

        public Task<List<SupervisionChangeLimitRow>> GetChangedContractsAsync(int? branchId) =>
            ChangedAsync(_context.SupervisionContracts.AsNoTracking().Where(c => OpenProjects.Contains(c.Project.Status) && (branchId == null || c.Project.BranchId == branchId)));

        public Task<Dictionary<int, string>> GetBranchNamesAsync(IReadOnlyCollection<int> branchIds) =>
            _context.Branches.AsNoTracking().Where(b => branchIds.Contains(b.Id)).Select(b => new { b.Id, b.Name }).ToDictionaryAsync(b => b.Id, b => b.Name);

        public async Task<List<string>> GetRequestingPartiesAsync(int? branchId) =>
            (await _context.SupervisionTenders.AsNoTracking().Where(t => branchId == null || t.Project.BranchId == branchId).Select(t => t.RequestingParty).Distinct().ToListAsync())
            .Order(StringComparer.CurrentCulture).ToList();
    }
}
