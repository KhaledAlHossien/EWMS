using Application.Common;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;

namespace Application.Features.EngineeringSupervision.Tenders
{
    /// <summary>
    /// من يُخبَر بسير عملية التعاقد: صاحب الخطوة التالية بصلاحيته في الفرع، ومتابع المشروع بما حُسم منها. لكل شخص إشعار واحد عن
    /// الحدث، ولا إشعار لمن قام به.
    /// </summary>
    public class SupervisionTenderNotices
    {
        private readonly ISupervisionTenderService _service;
        private readonly SupervisionKit _kit;

        public SupervisionTenderNotices(ISupervisionTenderService service, SupervisionKit kit)
        {
            _service = service;
            _kit = kit;
        }

        /// <summary>حلّت خطوة: لمن يملك إحدى صلاحياتها في الفرع</summary>
        /// <param name="told">من أُخبر بالحدث نفسه، ويبدأ بمن قام به</param>
        public async Task StepAsync(SupervisionTender tender, HashSet<int> told, string title, string message, DateTime now, params string[] permissions) =>
            await _kit.NotifyAsync((await _kit.HoldersAsync(tender.Project.BranchId, permissions)).Select(u => u.Id).Where(told.Add).ToList(),
                NotificationType.SupervisionTenderStep, title, Text(tender, message), SupervisionKit.TenderNotice, tender.Id, now);

        /// <summary>اكتملت المسودة (بإضافتها أو تعديلها أو إعادة طرحها): لمن يعتمدها. الناقصة تنتظر من أعدّها فلا يُخبر بها</summary>
        public Task ReadyAsync(SupervisionTender tender, Viewer viewer, DateTime now) =>
            StepAsync(tender, [viewer.Id], "طلب تعاقد ينتظر الاعتماد", "اكتمل الطلب، ويُعتمد ليُعلن عنه", now, SupervisionPermissions.ApproveTender);

        /// <summary>حُسم شيء في العملية: لمتابع المشروع، وإلا لمن يعدّل طلبات التعاقد</summary>
        public async Task ProgressAsync(SupervisionTender tender, HashSet<int> told, string title, string message, DateTime now) =>
            await _kit.NotifyAsync((await _kit.FollowerOrHoldersAsync(tender.Project.FollowerUserId, tender.Project.BranchId, SupervisionPermissions.EditTender))
                .Where(told.Add).ToList(), NotificationType.SupervisionTenderStep, title, Text(tender, message), SupervisionKit.TenderNotice, tender.Id, now);

        /// <summary>تأمينات من لم يعد ينافس تنتظر قراراً: بعد الترسية، وبعد فشل العملية أو إلغائها أو توقيع عقدها</summary>
        public async Task GuaranteesAsync(SupervisionTender tender, HashSet<int> told, DateTime now)
        {
            if (await _service.CountIdleGuaranteesAsync(tender.Id) is > 0 and var held)
                await StepAsync(tender, told, "تأمينات عروض تنتظر الإفراج", $"تأمينات محجوزة لعروض لم تعد تنافس: {held}", now, SupervisionPermissions.DecideGuarantee);
        }

        /// <summary>أُرشف محضر جلسة أو كتاب ترسية أو إخطارها</summary>
        public async Task ArchivedAsync(SupervisionDocument document, Viewer viewer, DateTime now)
        {
            var tender = document.Tender!;
            HashSet<int> told = [viewer.Id];
            switch (document.Kind)
            {
                case SupervisionDocumentKind.TenderSession:
                    await SessionAsync(document.Session!, tender, told, now);
                    break;
                case SupervisionDocumentKind.TenderAward:
                    var winner = document.Award!.Bid.Contractor.Name;
                    await StepAsync(tender, told, "أُرسيت عملية تعاقد", $"الفائز {winner} بقيمة {SupervisionChanges.Number(document.Award.Value)} {SupervisionRules.Name(tender.Currency)} — يُخطر ثم يُنشأ عقده",
                        now, SupervisionPermissions.CreateContract, SupervisionPermissions.CreateDocument);
                    await GuaranteesAsync(tender, told, now);
                    await ProgressAsync(tender, told, "أُرسيت عملية تعاقد", $"الفائز {winner}", now);
                    break;
                case SupervisionDocumentKind.AwardNotice:
                    await ProgressAsync(tender, told, "أُخطر الفائز بعملية تعاقد", $"مهلته لاستكمال التعاقد حتى {document.ValidUntil:yyyy/MM/dd}", now);
                    break;
            }
        }

        private async Task SessionAsync(SupervisionTenderSession session, SupervisionTender tender, HashSet<int> told, DateTime now)
        {
            switch (tender.Status)
            {
                case SupervisionTenderStatus.TechnicalEvaluation:
                    await StepAsync(tender, told, "حان التقييم الفني لعروض", "اعتُمد محضر الوثائق — تُقيَّم المغلفات الفنية للمؤهلين", now,
                        SupervisionPermissions.EvaluateBid, SupervisionPermissions.CreateTenderSession);
                    break;
                case SupervisionTenderStatus.ObjectionPeriod:
                    await StepAsync(tender, told, "بدأت مهلة الاعتراض على نتيجة فنية", $"حتى {tender.ObjectionEndsOn:yyyy/MM/dd}، ثم يُفتح المالي", now,
                        SupervisionPermissions.EvaluateBid, SupervisionPermissions.RecordComplaint);
                    break;
                case SupervisionTenderStatus.FinancialOpening when session.Phase != SupervisionTenderPhase.Financial:
                    await FinancialAsync(tender, told, now);
                    break;
                case SupervisionTenderStatus.FinancialOpening when session.RecommendedBidId == null:
                    await StepAsync(tender, told, "لجنة فض توصي بإعلان فشل عملية تعاقد", "اعتُمد محضر الجلسة المالية بلا عرض موصى به", now, SupervisionPermissions.CloseTender);
                    break;
                case SupervisionTenderStatus.FinancialOpening:
                    await StepAsync(tender, told, "عملية تعاقد تنتظر كتاب الترسية", $"اعتُمد محضر الجلسة المالية، والموصى به {session.RecommendedBid!.Contractor.Name}", now,
                        SupervisionPermissions.CreateTenderAward);
                    break;
            }
        }

        /// <summary>حان المالي: لمن يُدخل الأسعار ولمن يكتب محضر جلسته</summary>
        public Task FinancialAsync(SupervisionTender tender, HashSet<int> told, DateTime now) =>
            StepAsync(tender, told, "حان فتح المالي لعملية تعاقد", "تُدخل أسعار العروض ثم يُكتب محضر الجلسة المالية", now,
                SupervisionPermissions.EnterBidPrices, SupervisionPermissions.CreateTenderSession);

        private static string Text(SupervisionTender tender, string message) =>
            $"{tender.Project.Code} — {tender.Project.Name}: {SupervisionTenderRules.Label(tender)} — {message}";
    }
}
