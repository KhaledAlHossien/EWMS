using Application.Common;
using Application.Features.EngineeringSupervision.Contracts;
using Application.Features.EngineeringSupervision.Tenders;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;

namespace Application.Features.EngineeringSupervision.Documents
{
    /// <summary>
    /// من يُخبَر بأرشفة وثيقة: متابع المشروع بما غيّر مرحلة العقد، ومن حلّت خطوته بعدها (لجنة استلام، محاضرها، غرامة تأخير…).
    /// لكل شخص إشعار واحد عن الوثيقة، ولا إشعار لمن أرشفها.
    /// </summary>
    public class SupervisionArchiveNotices
    {
        private readonly SupervisionTenderNotices _tenders;
        private readonly SupervisionKit _kit;

        public SupervisionArchiveNotices(SupervisionTenderNotices tenders, SupervisionKit kit)
        {
            _tenders = tenders;
            _kit = kit;
        }

        public async Task NotifyAsync(SupervisionDocument document, Viewer viewer, DateTime now)
        {
            HashSet<int> told = [viewer.Id];
            if (document.Tender != null)
            {
                await _tenders.ArchivedAsync(document, viewer, now);
                return;
            }
            if (SupervisionDocumentRules.IsOpeningCommittee(document.Kind))
            {
                await CommitteeAsync(document, told, document.Kind == SupervisionDocumentKind.TechnicalOpeningCommittee ? "لجنة فض العروض الفنية" : "لجنة فض العروض المالية",
                    $"تعمل على جلسات فض عمليات التعاقد في الفرع{(document.ValidUntil is DateTime until ? $" حتى {until:yyyy/MM/dd}" : string.Empty)}", now);
                return;
            }
            if (document.Contract is not { } contract) return;
            var label = $"{SupervisionDocumentSupport.ProjectText(document)}: العقد {SupervisionContractSupport.Label(contract)}";
            switch (document.Kind)
            {
                case SupervisionDocumentKind.Commencement:
                    await MilestoneAsync(document, told, "بدأت مدة عقد",
                        $"{label} — المباشرة {contract.CommencementDate:yyyy/MM/dd} والإنجاز التعاقدي {PlannedEnd(contract):yyyy/MM/dd}", now);
                    break;
                case SupervisionDocumentKind.EndOfWorks:
                    await EndOfWorksAsync(document, contract, told, label, now);
                    break;
                case SupervisionDocumentKind.QuantityReport when contract.QuantityAlertAt == now:
                    // ولو كان المتابع هو من أرشف: لم يكن يعلم أن المحضر بلغ بها 80%
                    await _kit.NotifyAsync(await FollowerOrAsync(document, SupervisionPermissions.ViewQuantities), NotificationType.SupervisionQuantitiesConsumed,
                        "بلغت كميات عقد 80%", $"{label} — بلغ المنفَّذ 80% من كمياته أو أكثر: انظر في الحاجة إلى أمر زيادة أو الاستلام",
                        SupervisionKit.ContractNotice, contract.Id, now);
                    break;
                case SupervisionDocumentKind.ProvisionalCommittee:
                    await CommitteeAsync(document, told, "لجنة استلام مؤقت", label, now);
                    await NextStepAsync(document, told, "تشكّلت لجنة استلام مؤقت",
                        $"{label} — حان إعداد تقرير الجودة والحصر الفعلي ومطابقة الكشوف والمواد، ثم محضر الاستلام المؤقت", now,
                        SupervisionPermissions.CreateQualityReport, SupervisionPermissions.CreateQuantityReport, SupervisionPermissions.CreatePriceMatch,
                        SupervisionPermissions.CreateMaterialReport, SupervisionPermissions.CreateAcceptance);
                    break;
                case SupervisionDocumentKind.FinalCommittee:
                    await CommitteeAsync(document, told, "لجنة استلام نهائي", label, now);
                    await NextStepAsync(document, told, "تشكّلت لجنة استلام نهائي", $"{label} — حان إعداد محضر الاستلام النهائي", now, SupervisionPermissions.CreateAcceptance);
                    break;
                case SupervisionDocumentKind.ProvisionalAcceptance or SupervisionDocumentKind.FinalAcceptance:
                    await AcceptanceAsync(document, contract, told, label, now);
                    break;
                case SupervisionDocumentKind.PenaltyLetter:
                    await NextStepAsync(document, told, "غرامة تأخير على مقاول",
                        $"{label} — {SupervisionChanges.Number(document.Penalty!.Amount)} {SupervisionRules.Name(contract.Currency)} تُحسم من مستحقاته", now,
                        SupervisionPermissions.SignAsFinance);
                    break;
                case SupervisionDocumentKind.ContractorEvaluation when document.Evaluation!.Recommendation == SupervisionEvaluationRecommendation.StopContracting:
                    await NextStepAsync(document, told, "تقييم يوصي بإيقاف التعاقد مع مقاول", $"{contract.Contractor.Name} — {label}", now,
                        SupervisionPermissions.ChangeContractorStatus);
                    break;
            }
        }

        private async Task EndOfWorksAsync(SupervisionDocument document, SupervisionContract contract, HashSet<int> told, string label, DateTime now)
        {
            await MilestoneAsync(document, told, "انتهت أعمال عقد",
                $"{label} — انتهت أعماله في {contract.ActualEndDate:yyyy/MM/dd} (الإنجاز التعاقدي {PlannedEnd(contract):yyyy/MM/dd})", now);
            await NextStepAsync(document, told, "عقد ينتظر لجنة استلام مؤقت", $"{label} — انتهت أعماله في {contract.ActualEndDate:yyyy/MM/dd}", now,
                SupervisionPermissions.SignAsBranchHead);
            if (contract.ActualEndDate > PlannedEnd(contract))
                await NextStepAsync(document, told, "انتهت أعمال عقد متأخرة",
                    $"{label} — تأخر {SupervisionRules.DaysText((contract.ActualEndDate.Value - PlannedEnd(contract)!.Value).Days)} عن الإنجاز التعاقدي: انظر في غرامة التأخير", now,
                    SupervisionPermissions.CreatePenalty);
        }

        private async Task AcceptanceAsync(SupervisionDocument document, SupervisionContract contract, HashSet<int> told, string label, DateTime now)
        {
            var final = document.Kind == SupervisionDocumentKind.FinalAcceptance;
            if (document.EffectiveDate == null)
            {
                await MilestoneAsync(document, told, final ? "رُفض الاستلام النهائي لعقد" : "رُفض الاستلام المؤقت لعقد",
                    $"{label} — تُعالج ملاحظات اللجنة ثم يُعاد الكشف{(document.Acceptance!.CommitteeNotes is string notes ? $": {notes}" : string.Empty)}", now);
                return;
            }
            await MilestoneAsync(document, told, final ? "استُلم عقد نهائياً" : "استُلم عقد مؤقتاً",
                final ? $"{label} — الكشف {document.EffectiveDate:yyyy/MM/dd}"
                    : $"{label} — الكشف {document.EffectiveDate:yyyy/MM/dd}، والضمان حتى {contract.WarrantyEnd:yyyy/MM/dd}", now);
            if (final)
                await NextStepAsync(document, told, "عقد استُلم نهائياً وينتظر تأميناته", $"{label} — يُفرج عن تأميناته المحجوزة", now, SupervisionPermissions.DecideGuarantee);
        }

        // ════════════════════ المستلمون ════════════════════

        /// <summary>تغيّرت مرحلة العقد: لمتابع المشروع، وإلا لمن يعدّل العقود</summary>
        private async Task MilestoneAsync(SupervisionDocument document, HashSet<int> told, string title, string message, DateTime now) =>
            await _kit.NotifyAsync((await FollowerOrAsync(document, SupervisionPermissions.EditContract)).Where(told.Add).ToList(),
                NotificationType.SupervisionContractMilestone, title, message, SupervisionKit.ContractNotice, document.ContractId!.Value, now);

        /// <summary>خطوة تالية في العقد: لمن يملك صلاحية من صلاحياتها في الفرع</summary>
        private async Task NextStepAsync(SupervisionDocument document, HashSet<int> told, string title, string message, DateTime now, params string[] permissions) =>
            await _kit.NotifyAsync((await _kit.HoldersAsync(document.BranchId, permissions)).Select(u => u.Id).Where(told.Add).ToList(),
                NotificationType.SupervisionNextStep, title, message, SupervisionKit.ContractNotice, document.ContractId!.Value, now);

        /// <summary>أعضاؤها الذين يوقّعون محاضرها في النظام: يفتحون قرارها من الإشعار ولو لم يملكوا عرض الوثائق</summary>
        private async Task CommitteeAsync(SupervisionDocument document, HashSet<int> told, string committee, string label, DateTime now)
        {
            var members = document.Members.Where(m => m.UserId != null).Select(m => m.UserId!.Value).ToList();
            await _kit.NotifyAsync((await _kit.HoldersAmongAsync(members, document.BranchId, SupervisionPermissions.SignAsMember)).Where(told.Add).ToList(),
                NotificationType.SupervisionNextStep, $"أنت عضو في {committee}", label, SupervisionKit.DocumentNotice, document.Id, now);
        }

        private Task<List<int>> FollowerOrAsync(SupervisionDocument document, string fallbackPermission) =>
            _kit.FollowerOrHoldersAsync(document.Project!.FollowerUserId, document.BranchId, fallbackPermission);

        private static DateTime? PlannedEnd(SupervisionContract contract) => SupervisionRules.PlannedEnd(contract.CommencementDate, contract.DurationDays);
    }
}
