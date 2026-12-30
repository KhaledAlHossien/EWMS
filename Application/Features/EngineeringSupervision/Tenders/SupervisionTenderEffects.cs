using Application.Features.EngineeringSupervision.TenderSessions;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Tenders
{
    /// <summary>
    /// أثر أرشفة وثيقة تعاقد على عمليتها، والتراجع عنه: محضر الوثائق أو الفني ينقلها إلى المغلف التالي، وكتاب الترسية يرسيها،
    /// والإخطار يكتب مهلة الفائز. (محضر المالي توصية لا تنقلها: ينقلها كتاب الترسية.) تغيير على الكيانات المتتبَّعة يُحفظ مع الوثيقة.
    /// </summary>
    public class SupervisionTenderEffects
    {
        private readonly ISupervisionTenderService _service;
        private readonly ISupervisionTenderSessionService _sessions;
        private readonly ISupervisionBidService _bids;
        private readonly SupervisionKit _kit;

        public SupervisionTenderEffects(ISupervisionTenderService service, ISupervisionTenderSessionService sessions, ISupervisionBidService bids, SupervisionKit kit)
        {
            _service = service;
            _sessions = sessions;
            _bids = bids;
            _kit = kit;
        }

        public async Task ApplyAsync(SupervisionDocument document, DateTime now)
        {
            var tender = await LoadAsync(document, now);
            // جدول الجلسة كما اعتُمد، قبل أن يغيّر أي أثر حالات العروض
            if (document.Session is { } session)
                session.Results.AddRange(SupervisionTenderSessionResults.Of(tender, session.Phase, await _bids.GetForTenderAsync(tender.Id)));
            switch (document.Kind)
            {
                case SupervisionDocumentKind.TenderSession when document.Session!.Phase == SupervisionTenderPhase.Documents:
                    tender.Status = SupervisionTenderRules.AfterDocuments(tender.Path);
                    break;
                case SupervisionDocumentKind.TenderSession when document.Session!.Phase == SupervisionTenderPhase.Technical:
                    var days = (await _kit.SettingsAsync(document.BranchId)).ObjectionDays;
                    tender.Status = days > 0 ? SupervisionTenderStatus.ObjectionPeriod : SupervisionTenderStatus.FinancialOpening;
                    (tender.ObjectionEndsOn, tender.DeadlineAlertAt) = (days > 0 ? now.Date.AddDays(days) : null, null);
                    break;
                case SupervisionDocumentKind.TenderAward:
                    SupervisionTenderRules.Award(tender, document.Award!.BidId, document.Award.ReserveBidId);
                    // مسودة إخطار بقيت من ترسية انسحب فائزها تصير لهذه
                    foreach (var notice in await _service.GetOpenNoticesAsync(tender.Id)) notice.AwardDocumentId = document.Id;
                    break;
                case SupervisionDocumentKind.AwardNotice:
                    (tender.AwardDeadline, tender.DeadlineAlertAt, tender.SigningAlertAt) = (document.ValidUntil, null, null);
                    break;
            }
        }

        public async Task UndoAsync(SupervisionDocument document, DateTime now)
        {
            var tender = await LoadAsync(document, now);
            if (document.Session != null) await _sessions.ClearResultsAsync(document.Id);
            switch (document.Kind)
            {
                case SupervisionDocumentKind.TenderSession when document.Session!.Phase == SupervisionTenderPhase.Documents:
                    tender.Status = SupervisionTenderStatus.DocumentsOpening;
                    await _service.ClearTechnicalAsync(tender);
                    break;
                case SupervisionDocumentKind.TenderSession when document.Session!.Phase == SupervisionTenderPhase.Technical:
                    tender.Status = SupervisionTenderStatus.TechnicalEvaluation;
                    (tender.ObjectionEndsOn, tender.DeadlineAlertAt) = (null, null);
                    break;
                case SupervisionDocumentKind.TenderAward:
                    await EnsureNoContractAsync(tender);
                    SupervisionTenderRules.Unaward(tender);
                    break;
                case SupervisionDocumentKind.AwardNotice:
                    (tender.AwardDeadline, tender.DeadlineAlertAt, tender.SigningAlertAt) = (null, null, null);
                    break;
            }
        }

        private async Task EnsureNoContractAsync(SupervisionTender tender)
        {
            if (await _service.GetContractAsync(tender.Id) is { } contract)
                throw new InvalidOperationException($"أُنشئ من الترسية عقد ({SupervisionRules.Name(contract.Status)}) — ألغه أو احذفه أولاً");
        }

        /// <summary>العملية المتتبَّعة نفسها بعروضها؛ ورمز تزامنها يتغير مع كل أثر</summary>
        private async Task<SupervisionTender> LoadAsync(SupervisionDocument document, DateTime now)
        {
            var tender = (await _service.GetByIdAsync(document.TenderId!.Value))!;
            tender.UpdatedAt = now;
            return tender;
        }
    }
}
