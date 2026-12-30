using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionTenderService : SupervisionRepositoryBase, ISupervisionTenderService
    {
        /// <summary>عرض ما زال ينافس أو حسمته الترسية: ما عدا المستبعد والراسب والمنسحب</summary>
        private static readonly SupervisionBidStatus[] Valid =
        [
            SupervisionBidStatus.Received, SupervisionBidStatus.Qualified, SupervisionBidStatus.TechnicallyPassed,
            SupervisionBidStatus.Awarded, SupervisionBidStatus.Reserve, SupervisionBidStatus.NotAwarded
        ];

        public SupervisionTenderService(DataContext context) : base(context) { }

        public Task<SupervisionTender?> GetByIdAsync(int id) =>
            _context.SupervisionTenders
                .Include(t => t.Project).Include(t => t.Criteria).Include(t => t.Bids).ThenInclude(b => b.Contractor)
                .AsSplitQuery()
                .FirstOrDefaultAsync(t => t.Id == id);

        public Task LoadItemsAsync(SupervisionTender tender) =>
            _context.Entry(tender).Collection(t => t.Items).Query().Include(i => i.BoqItem.Boq).LoadAsync();

        /// <summary>الأسطر وحدها، ثم كل عدد باستعلام صغير (للسبب المكتوب في SupervisionDocumentService.GetDtosAsync)</summary>
        private async Task<List<SupervisionTenderDto>> RowsAsync(IReadOnlyCollection<int> ids)
        {
            var rows = await _context.SupervisionTenders.AsNoTracking().Where(t => ids.Contains(t.Id)).Select(t => new SupervisionTenderDto
            {
                Id = t.Id,
                Number = t.Number,
                Title = t.Title,
                Scope = t.Scope,
                Path = (int)t.Path,
                Status = (int)t.Status,
                ProjectId = t.ProjectId,
                ProjectCode = t.Project.Code,
                ProjectName = t.Project.Name,
                ProjectStatus = (int)t.Project.Status,
                BranchId = t.Project.BranchId,
                RequestingParty = t.RequestingParty,
                Justification = t.Justification,
                BudgetLine = t.BudgetLine,
                ReservationNumber = t.ReservationNumber,
                ReservedAmount = t.ReservedAmount,
                Currency = (int)t.Currency,
                EstimatedValue = t.EstimatedValue,
                SecretValue = t.SecretValue,
                MaxDurationDays = t.MaxDurationDays,
                InitialGuaranteeAmount = t.InitialGuaranteeAmount,
                OfferValidityDays = t.OfferValidityDays,
                Terms = new SupervisionTermsDto
                {
                    DailyPenaltyPercent = t.DailyPenaltyPercent,
                    PenaltyDoublesEveryDays = t.PenaltyDoublesEveryDays,
                    PenaltyCapPercent = t.PenaltyCapPercent,
                    MaxDelayDays = t.MaxDelayDays,
                    FinalGuaranteePercent = t.FinalGuaranteePercent,
                    RetentionPercent = t.RetentionPercent,
                    ChangeLimitPercent = t.ChangeLimitPercent,
                    WarrantyMonths = t.WarrantyMonths
                },
                PaymentTerms = t.PaymentTerms,
                DocsPassScore = t.DocsPassScore,
                TechnicalPassScore = t.TechnicalPassScore,
                TechnicalWeightPercent = t.TechnicalWeightPercent,
                AnnouncementNumber = t.AnnouncementNumber,
                OpensAt = t.OpensAt,
                ClosesAt = t.ClosesAt,
                ReceivingPlace = t.ReceivingPlace,
                InquiryContact = t.InquiryContact,
                ShortPeriodReason = t.ShortPeriodReason,
                ObjectionEndsOn = t.ObjectionEndsOn,
                AwardDeadline = t.AwardDeadline,
                ClosingReason = t.ClosingReason,
                ClosingCause = (int?)t.ClosingCause,
                StatusSince = t.StatusSince,
                ReadyAt = t.ReadyAt,
                Attempt = t.Attempt,
                PreviousTenderId = t.PreviousTenderId,
                PreviousTenderNumber = t.PreviousTender == null ? null : t.PreviousTender.Number,
                CreatedByName = t.CreatedBy.FullName,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt,
                RowVersion = t.RowVersion
            }).ToListAsync();
            if (rows.Count == 0) return rows;

            var bids = await _context.SupervisionBids.Where(b => ids.Contains(b.TenderId)).GroupBy(b => b.TenderId)
                .Select(g => new { g.Key, Count = g.Count(), Valid = g.Count(b => Valid.Contains(b.Status)) }).ToDictionaryAsync(g => g.Key);
            var awards = (await _context.SupervisionTenderAwards.AsNoTracking()
                .Where(a => ids.Contains(a.Document.TenderId!.Value) && a.Document.Status == SupervisionDocumentStatus.Archived && a.Bid.Status == SupervisionBidStatus.Awarded)
                .Select(a => new { TenderId = a.Document.TenderId!.Value, a.DocumentId, a.Bid.Contractor.Name, a.Value }).ToListAsync()).ToLookup(a => a.TenderId);
            var contracts = (await _context.SupervisionContracts.AsNoTracking()
                .Where(c => c.TenderId != null && ids.Contains(c.TenderId.Value) && c.Status != SupervisionContractStatus.Cancelled)
                .Select(c => new { TenderId = c.TenderId!.Value, c.Id, c.Number, c.Status }).ToListAsync()).ToLookup(c => c.TenderId);
            var complaints = await _context.SupervisionComplaints.Where(c => ids.Contains(c.TenderId) && c.Decision == SupervisionComplaintDecision.Pending)
                .GroupBy(c => c.TenderId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
            var files = await _context.SupervisionAttachments.Where(a => a.TenderId != null && ids.Contains(a.TenderId.Value)).GroupBy(a => a.TenderId!.Value)
                .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
            var next = (await _context.SupervisionTenders.AsNoTracking().Where(t => t.PreviousTenderId != null && ids.Contains(t.PreviousTenderId.Value))
                .Select(t => new { PreviousId = t.PreviousTenderId!.Value, t.Id, t.Number }).ToListAsync()).ToLookup(t => t.PreviousId);

            foreach (var row in rows)
            {
                if (bids.TryGetValue(row.Id, out var received)) (row.BidsCount, row.ValidBidsCount) = (received.Count, received.Valid);
                if (awards[row.Id].MaxBy(a => a.DocumentId) is { } award) (row.WinnerName, row.AwardedValue) = (award.Name, award.Value);
                if (contracts[row.Id].FirstOrDefault() is { } contract)
                    (row.ContractId, row.ContractNumber, row.ContractStatus) = (contract.Id, contract.Number, (int)contract.Status);
                if (next[row.Id].FirstOrDefault() is { } retender) (row.NextTenderId, row.NextTenderNumber) = (retender.Id, retender.Number);
                (row.PendingComplaintsCount, row.AttachmentsCount) = (complaints.GetValueOrDefault(row.Id), files.GetValueOrDefault(row.Id));
            }
            return rows;
        }

        public async Task<SupervisionTenderDto?> GetDtoAsync(int id) => (await RowsAsync([id])).SingleOrDefault();

        public async Task<List<SupervisionTenderItemDto>> GetItemsAsync(int id, bool withEstimates) =>
            (await _context.SupervisionTenderItems.AsNoTracking().Where(i => i.TenderId == id)
                .Select(i => new SupervisionTenderItemDto
                {
                    BoqItemId = i.BoqItemId,
                    BoqVersion = i.BoqItem.Boq.VersionNumber,
                    SortOrder = i.BoqItem.SortOrder,
                    Code = i.BoqItem.Code,
                    Description = i.BoqItem.Description,
                    Unit = i.BoqItem.Unit,
                    Quantity = i.Quantity,
                    BoqQuantity = i.BoqItem.Quantity,
                    EstimatedUnitPrice = withEstimates ? i.BoqItem.EstimatedUnitPrice : null
                })
                .ToListAsync())
            .OrderBy(i => i.SortOrder).ThenBy(i => i.BoqItemId).ToList();

        public async Task<List<SupervisionTenderCriterionDto>> GetCriteriaAsync(int id) =>
            (await _context.SupervisionTenderCriteria.AsNoTracking().Where(c => c.TenderId == id)
                .Select(c => new
                {
                    c.SortOrder,
                    Dto = new SupervisionTenderCriterionDto { Id = c.Id, Phase = (int)c.Phase, Title = c.Title, MaxScore = c.MaxScore, IsMandatory = c.IsMandatory }
                })
                .ToListAsync())
            .OrderBy(c => c.Dto.Phase).ThenBy(c => c.SortOrder).ThenBy(c => c.Dto.Id).Select(c => c.Dto).ToList();

        public async Task<List<SupervisionTenderPaperDto>> GetPapersAsync(int id) =>
            (await _context.SupervisionDocuments.AsNoTracking().Where(d => d.TenderId == id && d.Status != SupervisionDocumentStatus.Cancelled)
                .Select(d => new SupervisionTenderPaperDto
                {
                    DocumentId = d.Id,
                    Kind = (int)d.Kind,
                    Phase = d.Session == null ? null : (int?)d.Session.Phase,
                    Number = d.Number,
                    DocumentDate = d.DocumentDate,
                    Status = (int)d.Status
                })
                .ToListAsync())
            .OrderBy(d => d.DocumentId).ToList();

        public async Task<(List<SupervisionTenderDto> Items, int Total)> SearchAsync(SupervisionTenderFilterDto filter, int? branchLimit, int page, int pageSize)
        {
            var query = _context.SupervisionTenders.AsQueryable();
            if (branchLimit != null) query = query.Where(t => t.Project.BranchId == branchLimit);
            if (filter.BranchId is int branchId) query = query.Where(t => t.Project.BranchId == branchId);
            if (filter.ProjectId is int projectId) query = query.Where(t => t.ProjectId == projectId);
            if (filter.Status is int status) query = query.Where(t => (int)t.Status == status);
            if (filter.Path is int path) query = query.Where(t => (int)t.Path == path);
            if (filter.Active)
                query = query.Where(t => t.Status != SupervisionTenderStatus.Contracted && t.Status != SupervisionTenderStatus.Failed && t.Status != SupervisionTenderStatus.Cancelled);
            if (filter.ContractorId is int contractorId) query = query.Where(t => t.Bids.Any(b => b.ContractorId == contractorId));
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var text = filter.Search.Trim();
                query = query.Where(t => t.Number.Contains(text) || t.Title.Contains(text) || (t.AnnouncementNumber != null && t.AnnouncementNumber.Contains(text))
                    || t.Project.Code.Contains(text) || t.Project.Name.Contains(text));
            }

            var total = await query.CountAsync();
            var ids = await query.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).Select(t => t.Id).ToListAsync();
            if (ids.Count == 0) return ([], total);
            return ((await RowsAsync(ids)).OrderBy(r => ids.IndexOf(r.Id)).ToList(), total);
        }

        public Task<bool> HasAttachmentsAsync(int id) => _context.SupervisionAttachments.AnyAsync(a => a.TenderId == id);

        public Task<SupervisionTenderContractRow?> GetContractAsync(int id) =>
            _context.SupervisionContracts.AsNoTracking().Where(c => c.TenderId == id && c.Status != SupervisionContractStatus.Cancelled)
                .Select(c => new SupervisionTenderContractRow(c.Id, c.Number, c.Status)).FirstOrDefaultAsync();

        public Task<string?> GetRetenderNumberAsync(int id) =>
            _context.SupervisionTenders.Where(t => t.PreviousTenderId == id).Select(t => t.Number).FirstOrDefaultAsync();

        public Task<int> CountPendingComplaintsAsync(int id) =>
            _context.SupervisionComplaints.CountAsync(c => c.TenderId == id && c.Decision == SupervisionComplaintDecision.Pending);

        public async Task<int> CountIdleGuaranteesAsync(int id) =>
            (await _context.SupervisionGuarantees.AsNoTracking().Where(g => g.Bid!.TenderId == id && g.Status == SupervisionGuaranteeStatus.Held)
                .Select(g => new { Tender = g.Bid!.Tender.Status, Bid = g.Bid.Status }).ToListAsync())
            .Count(g => !SupervisionTenderRules.StillCompeting(g.Tender, g.Bid));

        public async Task ClearTechnicalAsync(SupervisionTender tender)
        {
            _context.SupervisionBidScores.RemoveRange(await _context.SupervisionBidScores
                .Where(s => s.Bid.TenderId == tender.Id && s.Criterion.Phase == SupervisionTenderPhase.Technical).ToListAsync());
            foreach (var bid in tender.Bids)
            {
                bid.TechnicalScore = null;
                if (bid.Status is not (SupervisionBidStatus.TechnicallyPassed or SupervisionBidStatus.TechnicallyFailed)) continue;
                (bid.Status, bid.ExclusionReason) = (SupervisionBidStatus.Qualified, null);
            }
        }

        public Task<List<SupervisionDocument>> GetOpenNoticesAsync(int id) =>
            _context.SupervisionDocuments.Where(d => d.TenderId == id && d.Kind == SupervisionDocumentKind.AwardNotice
                && d.Status != SupervisionDocumentStatus.Archived && d.Status != SupervisionDocumentStatus.Cancelled).ToListAsync();

        public async Task AddAsync(SupervisionTender tender)
        {
            _context.SupervisionTenders.Add(tender);
            await SaveChangesAsync();
        }

        public async Task UpdateAsync(SupervisionTender tender, byte[]? expectedRowVersion = null)
        {
            ExpectVersion(tender, expectedRowVersion);
            await SaveChangesAsync();
        }

        public async Task DeleteAsync(SupervisionTender tender)
        {
            _context.SupervisionTenders.Remove(tender);
            await SaveChangesAsync();
        }

        public async Task AddContractAsync(SupervisionTender tender, SupervisionContract contract, byte[]? expectedRowVersion)
        {
            _context.SupervisionContracts.Add(contract);
            await UpdateAsync(tender, expectedRowVersion);
        }

        // ════════════════════ التنبيه الدوري ════════════════════

        public async Task<List<SupervisionTenderAlertRow>> GetAlertRowsAsync(DateTime closingUntil, DateTime awardUntil, DateTime today) =>
            (await _context.SupervisionTenders.AsNoTracking()
                .Where(t => (t.Project.Status == SupervisionProjectStatus.Running || t.Project.Status == SupervisionProjectStatus.Suspended)
                    && ((t.Status == SupervisionTenderStatus.Receiving && t.ClosesAt <= closingUntil && t.OpeningAlertAt == null)
                        || (t.Status == SupervisionTenderStatus.ObjectionPeriod && t.ObjectionEndsOn < today && t.DeadlineAlertAt == null)
                        || (t.Status == SupervisionTenderStatus.Awarded && t.AwardDeadline < today && t.DeadlineAlertAt == null)
                        || (t.Status == SupervisionTenderStatus.Awarded && t.AwardDeadline >= today && t.AwardDeadline <= awardUntil && t.SigningAlertAt == null)))
                .Select(t => new
                {
                    t.Id,
                    t.Number,
                    t.Title,
                    t.Path,
                    t.Status,
                    t.Project.BranchId,
                    t.Project.FollowerUserId,
                    t.Project.Code,
                    t.Project.Name,
                    ClosesAt = t.ClosesAt!.Value,
                    t.AwardDeadline,
                    t.CommitteeAlertAt
                })
                .ToListAsync())
            .Select(t => new SupervisionTenderAlertRow(t.Id, t.Number, t.Title, t.Path, t.Status, t.BranchId, t.FollowerUserId, t.Code, t.Name, t.ClosesAt,
                t.AwardDeadline, t.CommitteeAlertAt))
            .ToList();

        public Task<bool> HasCommitteeAsync(int branchId, SupervisionDocumentKind kind, DateTime day) =>
            _context.SupervisionDocuments.AnyAsync(d => d.BranchId == branchId && d.Kind == kind && d.Status == SupervisionDocumentStatus.Archived
                && d.DocumentDate <= day.Date && (d.ValidUntil == null || d.ValidUntil >= day.Date));

        public Task MarkAlertsAsync(int id, DateTime? committee = null, DateTime? opening = null, DateTime? signing = null, DateTime? deadline = null) =>
            MarkAsync(_context.SupervisionTenders.Where(t => t.Id == id), t =>
            {
                t.CommitteeAlertAt = committee ?? t.CommitteeAlertAt;
                t.OpeningAlertAt = opening ?? t.OpeningAlertAt;
                t.SigningAlertAt = signing ?? t.SigningAlertAt;
                t.DeadlineAlertAt = deadline ?? t.DeadlineAlertAt;
            });
    }
}
