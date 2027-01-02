using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Approvals;
using Application.Features.EngineeringSupervision.Tenders;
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
                .Include(d => d.Branch).Include(d => d.Project).Include(d => d.Contract!.Contractor)
                .Include(d => d.Approvals).Include(d => d.Members)
                .Include(d => d.Visit).Include(d => d.QuantityReport).Include(d => d.MaterialReport)
                .Include(d => d.Acceptance!.CommitteeDocument.Members).Include(d => d.PriceMatch)
                .Include(d => d.InvestmentHandover).Include(d => d.Penalty).Include(d => d.Evaluation).Include(d => d.Warning)
                .Include(d => d.AnnexOf!.Document)
                .Include(d => d.Change!.Lines).ThenInclude(l => l.ContractItem)
                .Include(d => d.Tender!.Project).Include(d => d.Session!.CommitteeDocument.Members).Include(d => d.Session!.RecommendedBid!.Contractor)
                .Include(d => d.Award!.Session.CommitteeDocument.Members).Include(d => d.Award!.Session.Document.Members).Include(d => d.Award!.Bid.Contractor)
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
                    : d.Acceptance != null ? d.Acceptance.CommitteeDocumentId
                    : d.Session != null ? d.Session.CommitteeDocumentId
                    : d.Award != null ? d.Award.Session.CommitteeDocumentId : (int?)null,
                // متممو جلسة الفض مكتوبون على محضرها، ومعهم أعضاء قرار تشكيل لجنتها
                SessionId = d.Session != null ? d.Id : d.Award != null ? d.Award.SessionDocumentId : (int?)null,
                NeedsClosedFindings = d.Kind == SupervisionDocumentKind.PriceMatch
                    || (d.Kind == SupervisionDocumentKind.FinalAcceptance && d.Acceptance!.Result != SupervisionAcceptanceResult.Rejected),
                Dto = new SupervisionDocumentDto
                {
                    Id = d.Id,
                    ProjectId = d.ProjectId,
                    ProjectCode = d.Project == null ? null : d.Project.Code,
                    ProjectName = d.Project == null ? null : d.Project.Name,
                    ProjectStatus = d.Project == null ? null : (int?)d.Project.Status,
                    BranchId = d.BranchId,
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
                        ExtensionDays = d.Contract.ExtensionDays,
                        CommencementDate = d.Contract.CommencementDate,
                        ActualEndDate = d.Contract.ActualEndDate,
                        WarrantyStart = d.Contract.WarrantyStart,
                        WarrantyEnd = d.Contract.WarrantyEnd
                    },
                    Tender = d.Tender == null ? null : new SupervisionDocumentTenderDto
                    {
                        Id = d.Tender.Id,
                        Number = d.Tender.Number,
                        Title = d.Tender.Title,
                        Path = (int)d.Tender.Path,
                        Status = (int)d.Tender.Status,
                        Phase = d.Session == null ? null : (int?)d.Session.Phase,
                        WinnerStatus = d.Award == null ? null : (int?)d.Award.Bid.Status,
                        ReserveStatus = d.Award == null || d.Award.ReserveBid == null ? null : (int?)d.Award.ReserveBid.Status,
                        AwardDeadline = d.Tender.AwardDeadline
                    },
                    Kind = (int)d.Kind,
                    Source = (int)d.Source,
                    Number = d.Number,
                    PaperNumber = d.PaperNumber,
                    DocumentDate = d.DocumentDate,
                    EffectiveDate = d.EffectiveDate,
                    SiteHandoverDate = d.SiteHandoverDate,
                    ValidUntil = d.ValidUntil,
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
            // من يوقّع في النظام يُعرف عند الإرسال: أعضاء اللجنة (المكتوبون عليها أو في قرار تشكيلها) عدا من أُنشئ له سطر. ومنظم الجلسات مراقب لا يوقّع
            var sent = rows.Where(r => r.CommitteeId != null && r.Dto.Status != (int)SupervisionDocumentStatus.Draft)
                .ToDictionary(r => r.Dto.Id, r => (Committee: r.CommitteeId!.Value, Session: r.SessionId ?? 0));
            var committees = sent.Values.SelectMany(s => new[] { s.Committee, s.Session }).Where(id => id != 0).Distinct().ToList();
            var members = committees.Count == 0 ? [] : await _context.SupervisionCommitteeMembers
                .Where(m => committees.Contains(m.DocumentId) && m.Role != SupervisionCommitteeRole.Organizer)
                .GroupBy(m => m.DocumentId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
            await AddTenderFactsAsync(rows.Where(r => r.Dto.Tender != null).Select(r => r.Dto).ToList());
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
                if (sent.TryGetValue(dto.Id, out var by))
                    dto.PaperSigners = members.GetValueOrDefault(by.Committee) + members.GetValueOrDefault(by.Session)
                        - signers.Count(a => a.Kind == SupervisionApprovalKind.Membership);
                dto.AttachmentsCount = files[dto.Id].Count();
                dto.HasSignedScan = files[dto.Id].Contains(SupervisionAttachmentKind.SignedDocument);
                if (row.NeedsClosedFindings) dto.OpenFindings = findings.GetValueOrDefault(dto.Contract!.Id);
            }
            return rows.ToDictionary(r => r.Dto.Id, r => r.Dto);
        }

        /// <summary>أُدخل سعر في عمليتها؛ ومهلة الفائز لآخر إخطار مؤرشف وحده (ما قبله لترسية انسحب فائزها)، ومع كل إخطار كتاب ترسيته</summary>
        private async Task AddTenderFactsAsync(List<SupervisionDocumentDto> documents)
        {
            if (documents.Count == 0) return;
            var ids = documents.Select(d => d.Tender!.Id).Distinct().ToList();
            var priced = (await _context.SupervisionBids.Where(b => ids.Contains(b.TenderId) && b.Price != null).Select(b => b.TenderId).Distinct().ToListAsync()).ToHashSet();
            var (notice, archived) = ((int)SupervisionDocumentKind.AwardNotice, (int)SupervisionDocumentStatus.Archived);
            var latest = documents.All(d => d.Kind != notice || d.Status != archived) ? [] : await _context.SupervisionDocuments
                .Where(d => d.TenderId != null && ids.Contains(d.TenderId.Value) && d.Kind == SupervisionDocumentKind.AwardNotice && d.Status == SupervisionDocumentStatus.Archived)
                .GroupBy(d => d.TenderId!.Value).Select(g => new { g.Key, Id = g.Max(d => d.Id) }).ToDictionaryAsync(g => g.Key, g => g.Id);
            var noticeIds = documents.Where(d => d.Kind == notice).Select(d => d.Id).ToList();
            var awards = noticeIds.Count == 0 ? [] : await _context.SupervisionDocuments.AsNoTracking().Where(d => noticeIds.Contains(d.Id) && d.AwardDocumentId != null)
                .Select(d => new
                {
                    d.Id,
                    Award = new SupervisionDocumentAwardDto
                    {
                        DocumentId = d.NoticeOf!.DocumentId,
                        Number = d.NoticeOf.Document.PaperNumber ?? d.NoticeOf.Document.Number,
                        DocumentDate = d.NoticeOf.Document.DocumentDate,
                        WinnerName = d.NoticeOf.Bid.Contractor.Name,
                        WinnerCompany = d.NoticeOf.Bid.Contractor.CompanyName,
                        Value = d.NoticeOf.Value,
                        Currency = (int)d.Tender!.Currency,
                        DurationDays = d.NoticeOf.DurationDays
                    }
                }).ToDictionaryAsync(d => d.Id, d => d.Award);
            foreach (var document in documents)
            {
                document.Tender!.Award = awards.GetValueOrDefault(document.Id);
                document.Tender.HasPrices = priced.Contains(document.Tender.Id);
                if (document.Kind == notice && document.Status == archived && latest.GetValueOrDefault(document.Tender.Id) != document.Id) document.Tender.AwardDeadline = null;
            }
        }

        public async Task<(List<SupervisionDocumentDto> Items, int Total)> SearchAsync(SupervisionDocumentFilterDto filter, int? branchLimit,
            IReadOnlyCollection<SupervisionDocumentKind> kinds, int viewerId, int page, int pageSize)
        {
            var query = _context.SupervisionDocuments.Where(d => kinds.Contains(d.Kind));
            if (branchLimit != null) query = query.Where(d => d.BranchId == branchLimit);
            if (filter.BranchId is int branchId) query = query.Where(d => d.BranchId == branchId);
            if (filter.ProjectId is int projectId) query = query.Where(d => d.ProjectId == projectId);
            if (filter.ContractId is int contractId) query = query.Where(d => d.ContractId == contractId);
            if (filter.ContractorId is int contractorId) query = query.Where(d => d.Contract!.ContractorId == contractorId);
            if (filter.TenderId is int tenderId) query = query.Where(d => d.TenderId == tenderId);
            if (filter.ValidNow)
            {
                var today = DateTime.Today;
                query = query.Where(d => d.Status == SupervisionDocumentStatus.Archived && (d.ValidUntil == null || d.ValidUntil >= today));
            }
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
                    || (d.Summary != null && d.Summary.Contains(text)) || d.Project!.Code.Contains(text) || d.Project.Name.Contains(text)
                    || d.Tender!.Number.Contains(text) || d.Tender.Title.Contains(text));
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

        public async Task<SupervisionDocumentContent> GetContentAsync(int id)
        {
            var content = await CountsAsync(id);
            var session = await _context.SupervisionTenderSessions.AsNoTracking().Where(s => s.DocumentId == id).Select(s => new
            {
                s.Phase,
                s.Document.Tender!.Path,
                s.Document.TenderId,
                AllDeclared = s.CountMatches && s.NoBanned && s.NoKinship && s.OpenedInOrder != false && s.PricesVerified != false,
                RecommendedStatus = s.RecommendedBid == null ? null : (SupervisionBidStatus?)s.RecommendedBid.Status,
                s.IsUnanimous
            }).FirstOrDefaultAsync();
            if (session == null)
                return content with
                {
                    Award = await _context.SupervisionTenderAwards.AsNoTracking().Where(a => a.DocumentId == id)
                        .Select(a => new SupervisionAwardContent(a.BidId == a.Session.RecommendedBidId, a.Value, a.Bid.Price)).FirstOrDefaultAsync()
                };
            var bids = await _context.SupervisionBids.AsNoTracking().Where(b => b.TenderId == session.TenderId).Select(b => new { b.Status, Priced = b.Price != null }).ToListAsync();
            return content with
            {
                Session = new SupervisionSessionContent(session.Phase, bids.Count(b => SupervisionTenderRules.IsUnfinished(session.Path, session.Phase, b.Status, b.Priced)),
                    session.AllDeclared, session.RecommendedStatus, session.IsUnanimous)
            };
        }

        private Task<SupervisionDocumentContent> CountsAsync(int id)
        {
            var today = DateTime.Today;
            return _context.SupervisionDocuments.AsNoTracking().Where(d => d.Id == id).Select(d => new SupervisionDocumentContent(
                _context.SupervisionVisitChecks.Count(c => c.VisitId == d.Id) + _context.SupervisionFindings.Count(f => f.OpenedInDocumentId == d.Id)
                    + _context.SupervisionFindingFollowUps.Count(f => f.DocumentId == d.Id),
                _context.SupervisionQuantityLines.Count(l => l.ReportId == d.Id && l.SurveyQuantity != null),
                _context.SupervisionMaterialLines.Count(l => l.ReportId == d.Id),
                _context.SupervisionPriceMatchLines.Count(l => l.MatchId == d.Id),
                d.Evaluation == null ? 0 : _context.SupervisionEvaluationCriteria.Count(c => c.IsActive
                    && !_context.SupervisionEvaluationScores.Any(s => s.EvaluationId == d.Id && s.CriterionId == c.Id)),
                (d.Acceptance == null || d.Acceptance.CommitteeDocument.Status == SupervisionDocumentStatus.Archived)
                    && (d.PriceMatch == null || d.PriceMatch.QuantityReport.Document.Status == SupervisionDocumentStatus.Archived)
                    && (d.Session == null || d.Session.CommitteeDocument.Status == SupervisionDocumentStatus.Archived)
                    && (d.Award == null || d.Award.Session.Document.Status == SupervisionDocumentStatus.Archived)
                    && (d.AnnexOf == null || d.AnnexOf.Document.Status == SupervisionDocumentStatus.Archived),
                d.Summary != null, d.Warning != null && d.Warning.Deadline < today, null)).FirstAsync();
        }

        public Task<bool> HasAttachmentsAsync(int id) => _context.SupervisionAttachments.AnyAsync(a => a.DocumentId == id);

        public Task<bool> HasArchivedAsync(int contractId, IReadOnlyCollection<SupervisionDocumentKind> kinds) =>
            _context.SupervisionDocuments.AnyAsync(d => d.ContractId == contractId && kinds.Contains(d.Kind) && d.Status == SupervisionDocumentStatus.Archived);

        public Task<SupervisionPaperRow?> GetArchivedAsync(int contractId, SupervisionDocumentKind kind) =>
            _context.SupervisionDocuments.AsNoTracking()
                .Where(d => d.ContractId == contractId && d.Kind == kind && d.Status == SupervisionDocumentStatus.Archived)
                .OrderByDescending(d => d.Id).Select(d => new SupervisionPaperRow(d.PaperNumber ?? d.Number, d.DocumentDate)).FirstOrDefaultAsync();

        public async Task<List<SupervisionDocumentPickDto>> GetCommitteesAsync(SupervisionDocumentKind committee, int branchId, int? contractId) =>
            (await _context.SupervisionDocuments.AsNoTracking()
                .Where(d => d.BranchId == branchId && d.Kind == committee && d.ContractId == contractId && d.Status != SupervisionDocumentStatus.Cancelled)
                .Select(d => new { d.Id, d.Number, d.DocumentDate, d.Status, d.ValidUntil })
                .ToListAsync())
            .OrderByDescending(d => d.Status == SupervisionDocumentStatus.Archived).ThenByDescending(d => d.Status == SupervisionDocumentStatus.PendingSignatures)
            .ThenByDescending(d => d.Id)
            .Select(d => new SupervisionDocumentPickDto
            {
                Id = d.Id,
                Number = d.Number,
                Kind = (int)committee,
                KindName = SupervisionRules.Name(committee),
                DocumentDate = d.DocumentDate,
                Status = (int)d.Status,
                StatusName = SupervisionRules.Name(d.Status),
                ValidUntil = d.ValidUntil
            }).ToList();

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
                SupervisionDocumentKind.Commencement => live.Where(d => d.ContractId == contractId && (d.Kind == SupervisionDocumentKind.ChangeOrder
                    || d.Kind == SupervisionDocumentKind.ContractAnnex)),
                // آخر أمر معتمد وحده يُعاد مسودة: ما بعده قِيس عليه. والمطابقة قامت على بنوده وأسعاره إن غيّر شيئاً منها
                SupervisionDocumentKind.ChangeOrder => live.Where(d => d.ChangeDocumentId == id
                    || (d.ContractId == contractId && (d.Kind == SupervisionDocumentKind.PenaltyLetter
                        || (d.Kind == SupervisionDocumentKind.PriceMatch && (document.Change!.ValueChange != 0 || document.Change.Lines.Count > 0))
                        || (d.Change != null && d.Change.Sequence > document.Change!.Sequence)))),
                SupervisionDocumentKind.EndOfWorks => live.Where(d => d.ContractId == contractId && (d.Kind == SupervisionDocumentKind.ProvisionalCommittee
                    || d.Kind == SupervisionDocumentKind.ProvisionalAcceptance || d.Kind == SupervisionDocumentKind.PenaltyLetter)),
                // محضر مرفوض أُرشف بلا أثر لا يُبنى عليه شيء
                SupervisionDocumentKind.ProvisionalAcceptance when document.EffectiveDate != null => live.Where(d => d.ContractId == contractId
                    && (d.Kind == SupervisionDocumentKind.FinalCommittee || d.Kind == SupervisionDocumentKind.FinalAcceptance)),
                SupervisionDocumentKind.ProvisionalCommittee or SupervisionDocumentKind.FinalCommittee =>
                    live.Where(d => d.Acceptance != null && d.Acceptance.CommitteeDocumentId == id),
                SupervisionDocumentKind.QuantityReport or SupervisionDocumentKind.QuantitySurvey =>
                    live.Where(d => d.PriceMatch != null && d.PriceMatch.QuantityReportId == id),
                // التعاقد: القرار تقوم عليه محاضر لجنته، والمحضر ما بعده في العملية نفسها، والترسية إخطارها
                SupervisionDocumentKind.TechnicalOpeningCommittee or SupervisionDocumentKind.FinancialOpeningCommittee =>
                    live.Where(d => d.Session != null && d.Session.CommitteeDocumentId == id),
                SupervisionDocumentKind.TenderSession when document.Session!.Phase == SupervisionTenderPhase.Financial =>
                    live.Where(d => d.Award != null && d.Award.SessionDocumentId == id),
                SupervisionDocumentKind.TenderSession => live.Where(d => d.TenderId == document.TenderId && d.Session != null && d.Session.Phase > document.Session.Phase),
                SupervisionDocumentKind.TenderAward => live.Where(d => d.TenderId == document.TenderId && d.Kind == SupervisionDocumentKind.AwardNotice && d.Id > id),
                _ => null
            };
            return built == null ? null : await built.OrderBy(d => d.Id).Select(d => new SupervisionDependantRow(d.Kind, d.Number)).FirstOrDefaultAsync();
        }

        public Task<List<SupervisionDependantRow>> GetUsingAsync(int id) =>
            _context.SupervisionDocuments.AsNoTracking()
                .Where(d => (d.Acceptance != null && d.Acceptance.CommitteeDocumentId == id) || (d.PriceMatch != null && d.PriceMatch.QuantityReportId == id)
                    || (d.MaterialReport != null && d.MaterialReport.QuantityReportId == id)
                    || (d.Session != null && d.Session.CommitteeDocumentId == id) || (d.Award != null && d.Award.SessionDocumentId == id)
                    || d.AwardDocumentId == id || d.ChangeDocumentId == id)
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
    }
}
