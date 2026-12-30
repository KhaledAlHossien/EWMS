using Application.Features.EngineeringSupervision.Approvals;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Dashboards
{
    /// <summary>
    /// المصدر الوحيد لسؤال «أين تقف المعاملة، ومنذ متى، وعند من»: سطر واحد لكل عملية تعاقد أو عقد لم يُباشَر أو وثيقة تنتظر توقيعاً.
    /// ما يسير في مدته (تقديم مفتوح، مهلة اعتراض لم تنتهِ) لا ينتظر أحداً فلا يظهر.
    /// </summary>
    public static class SupervisionWaitingRules
    {
        /// <summary>أيام الانتظار بالتقويم؛ لا تكون سالبة لتاريخ ورقي سُجّل مقدماً</summary>
        public static int Days(DateTime since, DateTime now) => Math.Max(0, (now.Date - since.Date).Days);

        public static bool IsLate(int days, int targetDays) => days > targetDays;

        /// <summary>الخطوات بترتيب حدوثها؛ استكمال الطلب أولها</summary>
        public static int Order(SupervisionWaitingStep step) => step == SupervisionWaitingStep.Completion ? 0 : (int)step;

        public static IEnumerable<SupervisionWaitingStep> Steps => Enum.GetValues<SupervisionWaitingStep>().OrderBy(Order);

        // ════════════════════ عمليات التعاقد ════════════════════

        /// <param name="papers">محاضر العملية وكتاب ترسيتها وإخطارها</param>
        /// <param name="signatures">تواقيع الوثائق المنتظرة، برقم الوثيقة</param>
        /// <param name="oldestComplaint">أقدم تظلم لم يُبتّ فيه</param>
        /// <param name="hasContract">أُنشئ عقدها وهو قيد الإعداد: سطر العقد يغني عن سطرها</param>
        public static SupervisionWaiting? Of(SupervisionTenderStageRow tender, IReadOnlyCollection<SupervisionTenderPaperRow> papers,
            ILookup<int, SupervisionWaitingSignatureRow> signatures, DateTime? oldestComplaint, bool hasContract, DateTime now)
        {
            SupervisionWaiting At(SupervisionWaitingStep step, DateTime since, params string[] permissions) =>
                new(SupervisionEntityType.Tender, tender.Id, tender.BranchId, tender.Number, tender.Title, step, since, [.. permissions.Select(p => new SupervisionWaitingParty(p))])
                {
                    ProjectId = tender.ProjectId,
                    ProjectCode = tender.ProjectCode,
                    ProjectName = tender.ProjectName,
                    TenderId = tender.Id
                };

            SupervisionWaiting? Paper(params SupervisionDocumentKind[] kinds)
            {
                if (papers.Where(p => kinds.Contains(p.Kind) && p.Status != SupervisionDocumentStatus.Archived).MaxBy(p => p.DocumentId) is not { } paper) return null;
                var (step, since, parties) = OfPaper(paper.Status, paper.CreatedByUserId, paper.CreatedByName, paper.SubmittedAt, paper.MovedAt, [.. signatures[paper.DocumentId]]);
                return At(step, since) with { Parties = parties, DocumentId = paper.DocumentId, DocumentKind = paper.Kind, DocumentNumber = paper.Number };
            }

            switch (tender.Status)
            {
                // الناقص (أو المُعاد ولم يُعدَّل) عند من أعدّه، ومهلة من يعتمده من يوم اكتماله
                case SupervisionTenderStatus.Draft when tender.ReadyAt == null:
                    return At(SupervisionWaitingStep.Completion, tender.StatusSince) with { Parties = [new SupervisionWaitingParty(null, tender.CreatedByUserId, tender.CreatedByName)] };
                case SupervisionTenderStatus.Draft:
                    return At(SupervisionWaitingStep.Approval, tender.ReadyAt.Value, SupervisionPermissions.ApproveTender);
                case SupervisionTenderStatus.Approved:
                    return At(SupervisionWaitingStep.Announcement, tender.StatusSince, SupervisionPermissions.AnnounceTender);
                case SupervisionTenderStatus.Receiving:
                    return now >= tender.ClosesAt ? At(SupervisionWaitingStep.Opening, tender.ClosesAt.Value, SupervisionPermissions.EvaluateBid) : null;
                case SupervisionTenderStatus.ObjectionPeriod:
                    if (oldestComplaint is DateTime filed) return At(SupervisionWaitingStep.Complaints, filed, SupervisionPermissions.DecideComplaint);
                    return now.Date > tender.ObjectionEndsOn
                        ? At(SupervisionWaitingStep.FinancialOpening, tender.ObjectionEndsOn.Value, SupervisionPermissions.EvaluateBid) : null;
                case SupervisionTenderStatus.Awarded:
                    if (hasContract) return null;
                    if (Paper(SupervisionDocumentKind.AwardNotice) is { } notice) return notice;
                    if (tender.AwardDeadline == null) return At(SupervisionWaitingStep.Notice, tender.StatusSince, SupervisionPermissions.CreateDocument);
                    return At(SupervisionWaitingStep.ContractCreation, ArchivedAt(papers, SupervisionDocumentKind.AwardNotice) ?? tender.StatusSince, SupervisionPermissions.CreateContract);
            }

            if (SupervisionTenderRules.PhaseOf(tender.Status) is not { } phase) return null;
            if (Paper(SupervisionDocumentKind.TenderSession, SupervisionDocumentKind.TenderAward) is { } open) return open;
            if (phase != SupervisionTenderPhase.Financial)
                return At(SupervisionWaitingStep.Evaluation, tender.StatusSince, SupervisionPermissions.EvaluateBid, SupervisionPermissions.CreateTenderSession);
            return ArchivedAt(papers.Where(p => p.Phase == phase), SupervisionDocumentKind.TenderSession) is DateTime held
                ? At(SupervisionWaitingStep.Award, held, SupervisionPermissions.CreateTenderAward)
                : At(SupervisionWaitingStep.Evaluation, tender.StatusSince, SupervisionPermissions.EnterBidPrices, SupervisionPermissions.CreateTenderSession);
        }

        private static DateTime? ArchivedAt(IEnumerable<SupervisionTenderPaperRow> papers, SupervisionDocumentKind kind) =>
            papers.Where(p => p.Kind == kind && p.Status == SupervisionDocumentStatus.Archived).Max(p => (DateTime?)p.MovedAt);

        // ════════════════════ العقود قبل المباشرة ════════════════════

        /// <summary>تاريخا التوقيع والتصديق من العقد الورقي، لا من يوم تسجيلهما</summary>
        public static SupervisionWaiting? Of(SupervisionContractStageRow contract)
        {
            var (step, since, permission) = contract.Status switch
            {
                SupervisionContractStatus.Preparing => (SupervisionWaitingStep.ContractSigning, contract.StatusSince, SupervisionPermissions.SignContract),
                SupervisionContractStatus.AwaitingCertification => (SupervisionWaitingStep.Certification, contract.ContractDate ?? contract.StatusSince, SupervisionPermissions.SignContract),
                SupervisionContractStatus.AwaitingCommencement => (SupervisionWaitingStep.Commencement, contract.CertifiedDate ?? contract.StatusSince, SupervisionPermissions.CreateDocument),
                _ => (default, default, string.Empty)
            };
            return step == default ? null
                : new(SupervisionEntityType.Contract, contract.Id, contract.BranchId, contract.Number, contract.Title, step, since, [new(permission)])
                {
                    ProjectId = contract.ProjectId,
                    ProjectCode = contract.ProjectCode,
                    ProjectName = contract.ProjectName,
                    TenderId = contract.TenderId,
                    ContractId = contract.Id,
                    ContractorName = contract.ContractorName
                };
        }

        // ════════════════════ الوثائق ════════════════════

        public static SupervisionWaiting Of(SupervisionWaitingDocumentRow document, ILookup<int, SupervisionWaitingSignatureRow> signatures)
        {
            var (step, since, parties) = OfPaper(SupervisionDocumentStatus.PendingSignatures, document.CreatedByUserId, document.CreatedByName, document.SubmittedAt, document.MovedAt,
                [.. signatures[document.Id]]);
            return new(SupervisionEntityType.Document, document.Id, document.BranchId, document.Number, SupervisionRules.Name(document.Kind), step, since, parties)
            {
                ProjectId = document.ProjectId,
                ProjectCode = document.ProjectCode,
                ProjectName = document.ProjectName,
                ContractId = document.ContractId,
                ContractorName = document.ContractorName,
                DocumentId = document.Id,
                DocumentKind = document.Kind,
                DocumentNumber = document.Number
            };
        }

        /// <summary>
        /// بانتظار التواقيع: عند أصحاب الخطوة الحالية منذ آخر توقيع قبلها أو منذ الإرسال. مسودة أو مرفوضة أو اكتملت تواقيعها وتنقصها
        /// صورتها: عند من أعدّها منذ آخر حركة.
        /// </summary>
        private static (SupervisionWaitingStep, DateTime, IReadOnlyList<SupervisionWaitingParty>) OfPaper(SupervisionDocumentStatus status, int preparerId, string preparer,
            DateTime? submittedAt, DateTime movedAt, IReadOnlyCollection<SupervisionWaitingSignatureRow> signatures)
        {
            if (status != SupervisionDocumentStatus.PendingSignatures || signatures.Where(s => s.IsPending).Min(s => (int?)s.Step) is not int current)
                return (SupervisionWaitingStep.Preparation, movedAt, [new(null, preparerId, preparer)]);
            return (SupervisionWaitingStep.Signature, signatures.Where(s => s.Step < current).Max(s => s.DecidedAt) ?? submittedAt ?? movedAt,
                [.. signatures.Where(s => s.IsPending && s.Step == current).Select(s => s.Kind == SupervisionApprovalKind.Position && s.Role is { } role
                    ? new SupervisionWaitingParty(SupervisionSigningRules.PermissionOf(role), Capacity: SupervisionRules.Name(role))
                    : new SupervisionWaitingParty(null, s.UserId, s.UserName, SupervisionSigningRules.Capacity(s.Kind, s.Role, s.Title)))]);
        }
    }
}
