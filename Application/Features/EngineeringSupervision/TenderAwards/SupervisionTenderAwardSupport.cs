using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.TenderAwards
{
    /// <summary>ما تتشاركه عمليات كتب الترسية: الفائز والاحتياط والقيمة، والـ DTO بتنبيهاته</summary>
    public class SupervisionTenderAwardSupport
    {
        private readonly ISupervisionTenderAwardService _service;
        private readonly ISupervisionTenderService _tenders;
        private readonly SupervisionDocumentSupport _documents;

        public SupervisionTenderAwardSupport(ISupervisionTenderAwardService service, ISupervisionTenderService tenders, SupervisionDocumentSupport documents)
        {
            _service = service;
            _tenders = tenders;
            _documents = documents;
        }

        /// <summary>
        /// الفائز ما أوصى به المحضر، أو غيره بسبب مكتوب في الملخص. القيمة سعر عرضه أو أقل منه بالتفاوض، ومدته ما عرضه
        /// </summary>
        /// <param name="tender">العملية بعروضها</param>
        public static void Apply(SupervisionTenderAwardFormDto dto, SupervisionDocument document, SupervisionTender tender)
        {
            SupervisionDocumentSupport.ApplyHeader(document, dto);
            var (award, session) = (document.Award!, document.Award!.Session);
            if (document.DocumentDate < session.HeldAt.Date) throw new InvalidOperationException($"تاريخ كتاب الترسية قبل الجلسة المالية ({session.HeldAt:yyyy/MM/dd})");

            var bidId = dto.BidId ?? (award.BidId > 0 ? award.BidId : session.RecommendedBidId)
                ?? throw new InvalidOperationException("أوصى المحضر بإعلان الفشل — أعلن فشل العملية، أو اختر الفائز واكتب السبب في الملخص");
            var winner = SupervisionTenderRules.PricedFinalist(tender, bidId, "العرض المختار");
            if (winner.Id != session.RecommendedBidId && document.Summary == null)
                throw new InvalidOperationException(SupervisionTenderDocumentRules.NotRecommended);
            var reserve = dto.ReserveBidId is int reserveId ? SupervisionTenderRules.PricedFinalist(tender, reserveId, "العرض الاحتياط") : null;
            if (reserve?.Id == winner.Id) throw new InvalidOperationException("الاحتياط عرض غير الفائز");
            var value = dto.Value ?? winner.Price!.Value;
            if (value > winner.Price) throw new InvalidOperationException($"قيمة الترسية أكبر من سعر العرض ({SupervisionChanges.Number(winner.Price)})");

            (award.BidId, award.Bid) = (winner.Id, winner);
            (award.ReserveBidId, award.ReserveBid) = (reserve?.Id, reserve);
            (award.Value, award.DurationDays) = (value, dto.DurationDays ?? winner.DurationDays ?? tender.MaxDurationDays);
        }

        // ════════════════════ الـ DTO ════════════════════

        public async Task<List<SupervisionTenderAwardDto>> ListAsync(IReadOnlyList<SupervisionDocumentDto> headers, Viewer viewer)
        {
            var items = SupervisionDocumentSupport.Join(headers, await _service.GetDtosAsync(headers.Select(h => h.Id).ToList()), viewer);
            items.ForEach(Complete);
            return items;
        }

        private static void Complete(SupervisionTenderAwardDto dto) => dto.CurrencyName = SupervisionRules.Name((SupervisionCurrency)dto.Currency);

        public async Task<SupervisionTenderAwardDto> DetailAsync(SupervisionDocument document, Viewer viewer)
        {
            var header = await _documents.HeaderAsync(document.Id, viewer);
            var dto = (await _service.GetDtosAsync([document.Id])).GetValueOrDefault(document.Id)
                ?? throw SupervisionDocumentSupport.NotFound(SupervisionDocumentKind.TenderAward);
            dto.Document = header;
            Complete(dto);
            // توقّعه لجنة الجلسة المالية ومتمموها
            header.Members =
            [
                .. await _documents.MembersAsync(document.Award!.Session.CommitteeDocumentId, SupervisionDocumentKind.FinancialOpeningCommittee, header.BranchId),
                .. await _documents.MembersAsync(dto.SessionDocumentId, SupervisionDocumentKind.TenderSession, header.BranchId)
            ];
            if (header.Status == (int)SupervisionDocumentStatus.Archived) return dto;
            if (!dto.IsRecommended) header.Warnings.Add("الفائز غير ما أوصى به محضر الجلسة المالية");
            var tender = (await _tenders.GetDtoAsync(document.TenderId!.Value))!;
            if (dto.DurationDays > tender.MaxDurationDays)
                header.Warnings.Add($"مدة التنفيذ {SupervisionRules.DaysText(dto.DurationDays)} أطول من المطلوب ({SupervisionRules.DaysText(tender.MaxDurationDays)})");
            if (tender.PendingComplaintsCount > 0) header.Warnings.Add($"تظلمات لم يُبتّ فيها: {tender.PendingComplaintsCount}");
            return dto;
        }
    }
}
