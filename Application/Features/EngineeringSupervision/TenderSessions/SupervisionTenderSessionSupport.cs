using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Bids;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.TenderSessions
{
    /// <summary>ما تتشاركه عمليات محاضر الجلسات: لجنة الجلسة وتوصيتها، والـ DTO بجدول عروضها وتنبيهاته</summary>
    public class SupervisionTenderSessionSupport
    {
        private readonly ISupervisionTenderSessionService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionBidSupport _bids;

        public SupervisionTenderSessionSupport(ISupervisionTenderSessionService service, SupervisionDocumentSupport documents, SupervisionBidSupport bids)
        {
            _service = service;
            _documents = documents;
            _bids = bids;
        }

        // ════════════════════ التطبيق ════════════════════

        /// <param name="tender">عملية المحضر بعروضها</param>
        public async Task ApplyAsync(SupervisionTenderSessionFormDto dto, SupervisionDocument document, SupervisionTender tender)
        {
            SupervisionDocumentSupport.ApplyHeader(document, dto);
            var session = document.Session!;
            var heldAt = SupervisionRules.Local(dto.HeldAt);
            var committee = await CommitteeAsync(dto.CommitteeDocumentId, session, tender.Project.BranchId, heldAt);
            if (SupervisionTenderDocumentRules.HeldAtProblem(heldAt, tender.ClosesAt!.Value, committee.DocumentDate, committee.ValidUntil, DateTime.Now) is string problem)
                throw new InvalidOperationException(problem);
            if (document.DocumentDate < heldAt.Date) throw new InvalidOperationException($"تاريخ المحضر قبل انعقاد الجلسة ({heldAt:yyyy/MM/dd})");

            (session.CommitteeDocumentId, session.CommitteeDocument) = (committee.Id, committee);
            (session.HeldAt, session.Place, session.ObserverName) = (heldAt, SupervisionRules.Clean(dto.Place), SupervisionRules.Clean(dto.ObserverName));
            (session.CountMatches, session.NoBanned, session.NoKinship) = (dto.CountMatches, dto.NoBanned, dto.NoKinship);
            ApplyRecommendation(dto, session, tender);

            await _documents.SetMembersAsync(document, dto.Members);
            var others = await _service.GetMembersAsync(tender.Id, OtherCommittee(session.Phase), document.Id);
            if ((SupervisionTenderDocumentRules.DuplicateProblem(committee.Members, document.Members)
                    ?? SupervisionTenderDocumentRules.OverlapProblem(committee.Members.Concat(document.Members), others)) is string members)
                throw new InvalidOperationException(members);
        }

        private static SupervisionDocumentKind OtherCommittee(SupervisionTenderPhase phase) =>
            SupervisionTenderDocumentRules.CommitteeOf(phase) == SupervisionDocumentKind.FinancialOpeningCommittee
                ? SupervisionDocumentKind.TechnicalOpeningCommittee : SupervisionDocumentKind.FinancialOpeningCommittee;

        /// <summary>التوصية في محضر المالي وحده: عرض مسعَّر ما زال ينافس، أو لا أحد (توصية بإعلان الفشل)</summary>
        private static void ApplyRecommendation(SupervisionTenderSessionFormDto dto, SupervisionTenderSession session, SupervisionTender tender)
        {
            var bid = session.Phase == SupervisionTenderPhase.Financial && dto.RecommendedBidId is int id
                ? SupervisionTenderRules.PricedFinalist(tender, id, "العرض الموصى به") : null;
            (session.RecommendedBidId, session.RecommendedBid) = (bid?.Id, bid);
            session.IsUnanimous = session.Phase == SupervisionTenderPhase.Financial ? dto.IsUnanimous : null;
        }

        private async Task<SupervisionDocument> CommitteeAsync(int? chosenId, SupervisionTenderSession session, int branchId, DateTime heldAt)
        {
            var kind = SupervisionTenderDocumentRules.CommitteeOf(session.Phase);
            var id = chosenId is > 0 ? chosenId : session.CommitteeDocumentId > 0 ? session.CommitteeDocumentId : await _service.FindCommitteeAsync(branchId, kind, heldAt);
            if (id == null)
                throw new InvalidOperationException($"لا {SupervisionRules.Name(kind)} في الفرع يسري يوم الجلسة — أضفه أولاً: أعضاؤه هم من يوقّع المحضر");
            return await _service.GetCommitteeAsync(id.Value, branchId, kind) ?? throw new KeyNotFoundException("قرار تشكيل اللجنة غير موجود في الفرع لهذه المرحلة");
        }

        // ════════════════════ الـ DTO ════════════════════

        private static void Complete(SupervisionTenderSessionDto dto)
        {
            dto.PhaseName = SupervisionRules.Name((SupervisionTenderPhase)dto.Phase);
            dto.CommitteeStatusName = SupervisionRules.Name((SupervisionDocumentStatus)dto.CommitteeStatus);
        }

        public async Task<List<SupervisionTenderSessionDto>> ListAsync(IReadOnlyList<SupervisionDocumentDto> headers, Viewer viewer)
        {
            var items = SupervisionDocumentSupport.Join(headers, await _service.GetDtosAsync(headers.Select(h => h.Id).ToList()), viewer);
            items.ForEach(Complete);
            return items;
        }

        public async Task<SupervisionTenderSessionDto> DetailAsync(int id, Viewer viewer)
        {
            var header = await _documents.HeaderAsync(id, viewer);
            var dto = (await _service.GetDtosAsync([id])).GetValueOrDefault(id) ?? throw SupervisionDocumentSupport.NotFound(SupervisionDocumentKind.TenderSession);
            dto.Document = header;
            Complete(dto);
            var phase = (SupervisionTenderPhase)dto.Phase;
            header.Members = [.. await _documents.MembersAsync(dto.CommitteeDocumentId, SupervisionTenderDocumentRules.CommitteeOf(phase), header.BranchId), .. header.Members];
            // جدول الجلسة: ما فُتح فيها، ومعه من أُخرج من المنافسة فيها
            var bids = await _bids.ListAsync(header.Tender!.Id, viewer);
            dto.Bids = bids.Where(b => phase switch
            {
                SupervisionTenderPhase.Documents => true,
                SupervisionTenderPhase.Technical => b.TechnicalScore != null || b.Status == (int)SupervisionBidStatus.Qualified,
                _ => b.Price != null || SupervisionTenderRules.ReachedFinancial((SupervisionTenderPath)header.Tender.Path, (SupervisionBidStatus)b.Status)
            }).ToList();
            if (header.Status == (int)SupervisionDocumentStatus.Archived || phase != SupervisionTenderPhase.Financial) return dto;

            var ranked = dto.Bids.Where(b => b.Rank != null).ToList();
            if (ranked.Count == 1) header.Warnings.Add(SupervisionTenderRules.LoneBid((SupervisionTenderPath)header.Tender.Path));
            if (dto.RecommendedBidId is int recommended && ranked.FirstOrDefault(b => b.Id == recommended) is { Rank: > 1 } bid)
                header.Warnings.Add($"العرض الموصى به ليس الأول: رتبته {bid.Rank} من {ranked.Count} — اشرح السبب في الملخص");
            return dto;
        }
    }
}
