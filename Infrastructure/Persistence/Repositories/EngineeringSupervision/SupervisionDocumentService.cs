using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Approvals;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionDocumentService : SupervisionRepositoryBase, ISupervisionDocumentService
    {
        public SupervisionDocumentService(DataContext context) : base(context) { }

        public Task<SupervisionDocument?> GetByIdAsync(int id) =>
            _context.SupervisionDocuments
                .Include(d => d.Project).Include(d => d.Contract!.Contractor)
                .Include(d => d.Approvals).Include(d => d.Members)
                .Include(d => d.Visit).Include(d => d.QuantityReport).Include(d => d.MaterialReport)
                .Include(d => d.Acceptance!.CommitteeDocument.Members).Include(d => d.PriceMatch)
                .Include(d => d.InvestmentHandover).Include(d => d.Penalty).Include(d => d.Evaluation)
                .AsSplitQuery()
                .FirstOrDefaultAsync(d => d.Id == id);

        public async Task<SupervisionDocumentDto?> GetDtoAsync(int id, int viewerId) =>
            (await GetDtosAsync([id], viewerId)).GetValueOrDefault(id);

        /// <summary>
        /// الأسطر وحدها، ثم كل عدد باستعلام صغير: عدٌّ مرتبط بكل سطر داخل استعلام واحد عريض يجعل الخادم يقدّر آلاف الأسطر، فيطلب
        /// ذاكرة 44 MB لصفحة من 20 وثيقة وينتظرها.
        /// </summary>
        public async Task<Dictionary<int, SupervisionDocumentDto>> GetDtosAsync(IReadOnlyCollection<int> ids, int viewerId)
        {
            var rows = await _context.SupervisionDocuments.AsNoTracking().Where(d => ids.Contains(d.Id)).Select(d => new
            {
                CommitteeId = d.Kind == SupervisionDocumentKind.QualityReport || d.Kind == SupervisionDocumentKind.QuantitySurvey ? d.Id
                    : d.Acceptance == null ? (int?)null : d.Acceptance.CommitteeDocumentId,
                NeedsClosedFindings = d.Kind == SupervisionDocumentKind.PriceMatch
                    || (d.Kind == SupervisionDocumentKind.FinalAcceptance && d.Acceptance!.Result != SupervisionAcceptanceResult.Rejected),
                Dto = new SupervisionDocumentDto
                {
                    Id = d.Id,
                    ProjectId = d.ProjectId,
                    ProjectCode = d.Project.Code,
                    ProjectName = d.Project.Name,
                    ProjectStatus = (int)d.Project.Status,
                    BranchId = d.Project.BranchId,
                    Contract = d.Contract == null ? null : new SupervisionDocumentContractDto
                    {
                        Id = d.Contract.Id,
                        Number = d.Contract.Number,
                        Title = d.Contract.Title,
                        ContractorName = d.Contract.Contractor.Name,
                        Status = (int)d.Contract.Status,
                        ContractDate = d.Contract.ContractDate,
                        CertifiedDate = d.Contract.CertifiedDate,
                        DurationDays = d.Contract.DurationDays,
                        CommencementDate = d.Contract.CommencementDate,
                        ActualEndDate = d.Contract.ActualEndDate,
                        WarrantyStart = d.Contract.WarrantyStart,
                        WarrantyEnd = d.Contract.WarrantyEnd
                    },
                    Kind = (int)d.Kind,
                    Source = (int)d.Source,
                    Number = d.Number,
                    PaperNumber = d.PaperNumber,
                    DocumentDate = d.DocumentDate,
                    EffectiveDate = d.EffectiveDate,
                    SiteHandoverDate = d.SiteHandoverDate,
                    Summary = d.Summary,
                    Status = (int)d.Status,
                    StatusReason = d.StatusReason,
                    SubmittedAt = d.SubmittedAt,
                    CreatedByName = d.CreatedBy.FullName,
                    CreatedAt = d.CreatedAt,
                    UpdatedAt = d.UpdatedAt,
                    RowVersion = d.RowVersion,
                    ResultsEntered = d.Visit == null || d.Visit.EnteredAt != null
                }
            }).ToListAsync();
            if (rows.Count == 0) return [];

            var signatures = (await _context.SupervisionApprovals.AsNoTracking().Where(a => ids.Contains(a.DocumentId))
                .Select(a => new { a.DocumentId, a.Kind, a.Decision, a.UserId }).ToListAsync()).ToLookup(a => a.DocumentId);
            var files = (await _context.SupervisionAttachments.AsNoTracking().Where(a => a.DocumentId != null && ids.Contains(a.DocumentId.Value))
                .Select(a => new { DocumentId = a.DocumentId!.Value, a.Kind }).ToListAsync()).ToLookup(a => a.DocumentId, a => a.Kind);
            // من يوقّع في النظام يُعرف عند الإرسال: أعضاء اللجنة (المكتوبون عليها أو في قرار تشكيلها) عدا من أُنشئ له سطر
            var sent = rows.Where(r => r.CommitteeId != null && r.Dto.Status != (int)SupervisionDocumentStatus.Draft).ToDictionary(r => r.Dto.Id, r => r.CommitteeId!.Value);
            var committees = sent.Values.Distinct().ToList();
            var members = committees.Count == 0 ? [] : await _context.SupervisionCommitteeMembers.Where(m => committees.Contains(m.DocumentId))
                .GroupBy(m => m.DocumentId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
            var contracts = rows.Where(r => r.NeedsClosedFindings).Select(r => r.Dto.Contract!.Id).Distinct().ToList();
            var findings = contracts.Count == 0 ? [] : await _context.SupervisionFindings
                .Where(f => contracts.Contains(f.ContractId) && f.Status == SupervisionFindingStatus.Open)
                .GroupBy(f => f.ContractId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);

            foreach (var row in rows)
            {
                var (dto, signers) = (row.Dto, signatures[row.Dto.Id]);
                dto.SignaturesCount = signers.Count(a => a.Kind != SupervisionApprovalKind.PaperName);
                dto.SignedCount = signers.Count(a => a.Decision is SupervisionApprovalDecision.Approved or SupervisionApprovalDecision.ApprovedWithNotes);
                dto.IsMine = signers.Any(a => a.UserId == viewerId);
                if (sent.TryGetValue(dto.Id, out var committee))
                    dto.PaperSigners = members.GetValueOrDefault(committee) - signers.Count(a => a.Kind == SupervisionApprovalKind.Membership);
                dto.AttachmentsCount = files[dto.Id].Count();
                dto.HasSignedScan = files[dto.Id].Contains(SupervisionAttachmentKind.SignedDocument);
                if (row.NeedsClosedFindings) dto.OpenFindings = findings.GetValueOrDefault(dto.Contract!.Id);
            }
            return rows.ToDictionary(r => r.Dto.Id, r => r.Dto);
        }

        public async Task<(List<SupervisionDocumentDto> Items, int Total)> SearchAsync(SupervisionDocumentFilterDto filter, int? branchLimit,
            IReadOnlyCollection<SupervisionDocumentKind> kinds, int viewerId, int page, int pageSize)
        {
            var query = _context.SupervisionDocuments.Where(d => kinds.Contains(d.Kind));
            if (branchLimit != null) query = query.Where(d => d.Project.BranchId == branchLimit);
            if (filter.BranchId is int branchId) query = query.Where(d => d.Project.BranchId == branchId);
            if (filter.ProjectId is int projectId) query = query.Where(d => d.ProjectId == projectId);
            if (filter.ContractId is int contractId) query = query.Where(d => d.ContractId == contractId);
            if (filter.Kind is int kind) query = query.Where(d => (int)d.Kind == kind);
            if (filter.Status is int status) query = query.Where(d => (int)d.Status == status);
            if (filter.Source is int source) query = query.Where(d => (int)d.Source == source);
            if (filter.AwaitingScan)
            {
                var electronic = SupervisionSigningRules.ElectronicKinds;
                query = query.Where(d => ((d.Status == SupervisionDocumentStatus.Draft && !electronic.Contains(d.Kind))
                        || (d.Status == SupervisionDocumentStatus.PendingSignatures && !d.Approvals.Any(a => a.Decision == SupervisionApprovalDecision.Pending)))
                    && !_context.SupervisionAttachments.Any(a => a.DocumentId == d.Id && a.Kind == SupervisionAttachmentKind.SignedDocument));
            }
            if (filter.From is DateTime from) query = query.Where(d => d.DocumentDate >= from.Date);
            if (filter.To is DateTime to) query = query.Where(d => d.DocumentDate <= to.Date);
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var text = filter.Search.Trim();
                query = query.Where(d => d.Number.Contains(text) || (d.PaperNumber != null && d.PaperNumber.Contains(text))
                    || (d.Summary != null && d.Summary.Contains(text)) || d.Project.Code.Contains(text) || d.Project.Name.Contains(text));
            }

            var total = await query.CountAsync();
            var ids = await query.OrderByDescending(d => d.DocumentDate).ThenByDescending(d => d.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).Select(d => d.Id).ToListAsync();
            if (ids.Count == 0) return ([], total);
            var rows = await GetDtosAsync(ids, viewerId);
            return (ids.Where(rows.ContainsKey).Select(id => rows[id]).ToList(), total);
        }

        public async Task<Dictionary<int, List<SupervisionPersonDto>>> GetPeopleAsync(IReadOnlyCollection<int> ids) =>
            (await _context.SupervisionApprovals.AsNoTracking().Where(a => ids.Contains(a.DocumentId) && a.Kind == SupervisionApprovalKind.PaperName)
                .Select(a => new { a.DocumentId, a.Id, a.SortOrder, a.UserId, Name = a.User == null ? a.PersonName : a.User.FullName, a.Title })
                .ToListAsync())
            .GroupBy(a => a.DocumentId)
            .ToDictionary(g => g.Key, g => g.OrderBy(a => a.SortOrder).ThenBy(a => a.Id)
                .Select(a => new SupervisionPersonDto { UserId = a.UserId, Name = a.Name ?? string.Empty, Title = a.Title })
                .ToList());

        public async Task<List<SupervisionCommitteeMemberDto>> GetMembersAsync(int id) =>
            (await _context.SupervisionCommitteeMembers.AsNoTracking().Where(m => m.DocumentId == id)
                .Select(m => new { m.Id, m.SortOrder, m.UserId, Name = m.User == null ? m.PersonName : m.User.FullName, m.Role, m.JobTitle })
                .ToListAsync())
            .OrderBy(m => m.SortOrder).ThenBy(m => m.Id)
            .Select(m => new SupervisionCommitteeMemberDto { UserId = m.UserId, Name = m.Name ?? string.Empty, Role = (int)m.Role, JobTitle = m.JobTitle })
            .ToList();

        public Task<SupervisionDocumentContent> GetContentAsync(int id) =>
            _context.SupervisionDocuments.AsNoTracking().Where(d => d.Id == id).Select(d => new SupervisionDocumentContent(
                _context.SupervisionVisitChecks.Count(c => c.VisitId == d.Id) + _context.SupervisionFindings.Count(f => f.OpenedInDocumentId == d.Id)
                    + _context.SupervisionFindingFollowUps.Count(f => f.DocumentId == d.Id),
                _context.SupervisionQuantityLines.Count(l => l.ReportId == d.Id && l.SurveyQuantity != null),
                _context.SupervisionMaterialLines.Count(l => l.ReportId == d.Id),
                _context.SupervisionPriceMatchLines.Count(l => l.MatchId == d.Id),
                d.Evaluation == null ? 0 : _context.SupervisionEvaluationCriteria.Count(c => c.IsActive
                    && !_context.SupervisionEvaluationScores.Any(s => s.EvaluationId == d.Id && s.CriterionId == c.Id)),
                (d.Acceptance == null || d.Acceptance.CommitteeDocument.Status == SupervisionDocumentStatus.Archived)
                    && (d.PriceMatch == null || d.PriceMatch.QuantityReport.Document.Status == SupervisionDocumentStatus.Archived),
                d.Summary != null)).FirstAsync();

        public Task<bool> HasAttachmentsAsync(int id) => _context.SupervisionAttachments.AnyAsync(a => a.DocumentId == id);

        public Task<bool> HasArchivedAsync(int contractId, IReadOnlyCollection<SupervisionDocumentKind> kinds) =>
            _context.SupervisionDocuments.AnyAsync(d => d.ContractId == contractId && kinds.Contains(d.Kind) && d.Status == SupervisionDocumentStatus.Archived);

        public Task<SupervisionPaperRow?> GetArchivedAsync(int contractId, SupervisionDocumentKind kind) =>
            _context.SupervisionDocuments.AsNoTracking()
                .Where(d => d.ContractId == contractId && d.Kind == kind && d.Status == SupervisionDocumentStatus.Archived)
                .OrderByDescending(d => d.Id).Select(d => new SupervisionPaperRow(d.PaperNumber ?? d.Number, d.DocumentDate)).FirstOrDefaultAsync();

        public Task<int> CountOpenFindingsAsync(int contractId) =>
            _context.SupervisionFindings.CountAsync(f => f.ContractId == contractId && f.Status == SupervisionFindingStatus.Open);

        public Task<SupervisionOtherDocumentRow?> GetOtherAsync(int contractId, SupervisionDocumentKind kind, int exceptId) =>
            _context.SupervisionDocuments.AsNoTracking()
                .Where(d => d.ContractId == contractId && d.Kind == kind && d.Id != exceptId && d.Status != SupervisionDocumentStatus.Cancelled)
                .OrderByDescending(d => d.Id).Select(d => new SupervisionOtherDocumentRow(d.Number, d.Status)).FirstOrDefaultAsync();

        public async Task<SupervisionDependantRow?> GetLiveDependantAsync(SupervisionDocument document)
        {
            var (id, contractId) = (document.Id, document.ContractId);
            var live = _context.SupervisionDocuments.AsNoTracking()
                .Where(d => d.Status == SupervisionDocumentStatus.PendingSignatures || d.Status == SupervisionDocumentStatus.Archived);
            var built = document.Kind switch
            {
                SupervisionDocumentKind.EndOfWorks => live.Where(d => d.ContractId == contractId && (d.Kind == SupervisionDocumentKind.ProvisionalCommittee
                    || d.Kind == SupervisionDocumentKind.ProvisionalAcceptance || d.Kind == SupervisionDocumentKind.PenaltyLetter)),
                // محضر مرفوض أُرشف بلا أثر لا يُبنى عليه شيء
                SupervisionDocumentKind.ProvisionalAcceptance when document.EffectiveDate != null => live.Where(d => d.ContractId == contractId
                    && (d.Kind == SupervisionDocumentKind.FinalCommittee || d.Kind == SupervisionDocumentKind.FinalAcceptance)),
                SupervisionDocumentKind.ProvisionalCommittee or SupervisionDocumentKind.FinalCommittee =>
                    live.Where(d => d.Acceptance != null && d.Acceptance.CommitteeDocumentId == id),
                SupervisionDocumentKind.QuantityReport or SupervisionDocumentKind.QuantitySurvey =>
                    live.Where(d => d.PriceMatch != null && d.PriceMatch.QuantityReportId == id),
                _ => null
            };
            return built == null ? null : await built.OrderBy(d => d.Id).Select(d => new SupervisionDependantRow(d.Kind, d.Number)).FirstOrDefaultAsync();
        }

        public Task<List<SupervisionDependantRow>> GetUsingAsync(int id) =>
            _context.SupervisionDocuments.AsNoTracking()
                .Where(d => (d.Acceptance != null && d.Acceptance.CommitteeDocumentId == id) || (d.PriceMatch != null && d.PriceMatch.QuantityReportId == id)
                    || (d.MaterialReport != null && d.MaterialReport.QuantityReportId == id))
                .OrderBy(d => d.Id).Select(d => new SupervisionDependantRow(d.Kind, d.Number)).ToListAsync();

        public async Task AddAsync(SupervisionDocument document)
        {
            _context.SupervisionDocuments.Add(document);
            await SaveChangesAsync();
        }

        /// <summary>الوثيقة متتبَّعة، ومعها ما غيّرته الأرشفة (العقد ومحاضر الحصر التالية): حفظ واحد يقبلها كلها أو يرفضها</summary>
        public async Task UpdateAsync(SupervisionDocument document, byte[]? expectedRowVersion = null)
        {
            ExpectVersion(document, expectedRowVersion);
            await SaveChangesAsync();
        }

        public async Task DeleteAsync(SupervisionDocument document)
        {
            _context.SupervisionDocuments.Remove(document);
            await SaveChangesAsync();
        }

        public void Forget() => _context.ChangeTracker.Clear();
    }
}
