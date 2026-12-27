using Application.Common;
using Application.Features.EngineeringSupervision.Contracts;
using Application.Features.EngineeringSupervision.Quantities;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;

namespace Application.Features.EngineeringSupervision.Documents
{
    /// <summary>
    /// أثر الوثيقة المؤرشفة على عقدها، والتراجع عنه حين تعود مسودة: أمر المباشرة يبدأ مدة العقد، وكتاب الانتهاء ينهيها، ومحضر
    /// الحصر يدخل في المتراكم. الأثر يُحفظ مع الوثيقة في حفظ واحد، والإشعار بعده.
    /// </summary>
    public class SupervisionDocumentEffects
    {
        private readonly ISupervisionDocumentService _documents;
        private readonly ISupervisionQuantityService _quantities;
        private readonly ISupervisionContractService _contracts;
        private readonly SupervisionKit _kit;

        public SupervisionDocumentEffects(ISupervisionDocumentService documents, ISupervisionQuantityService quantities,
            ISupervisionContractService contracts, SupervisionKit kit)
        {
            _documents = documents;
            _quantities = quantities;
            _contracts = contracts;
            _kit = kit;
        }

        public async Task ApplyAsync(SupervisionDocument document, DateTime now)
        {
            if (document.Contract is not { } contract) return;
            switch (document.Kind)
            {
                case SupervisionDocumentKind.Commencement:
                    contract.CommencementDate = document.EffectiveDate;
                    contract.Status = SupervisionContractStatus.Running;
                    break;
                case SupervisionDocumentKind.EndOfWorks:
                    contract.ActualEndDate = document.EffectiveDate;
                    contract.Status = SupervisionContractStatus.WorksEnded;
                    break;
                case SupervisionDocumentKind.QuantityReport:
                    var reports = await _quantities.GetArchivedAsync(contract.Id);
                    reports.Add((await _quantities.GetWithLinesAsync(document.Id))!);
                    await MeasureAsync(contract, reports, now);
                    break;
                default:
                    return;
            }
            // رمز تزامن العقد: وثيقتان تغيّران أثره في اللحظة نفسها لا تمران معاً
            contract.UpdatedAt = now;
        }

        public async Task UndoAsync(SupervisionDocument document, DateTime now)
        {
            if (document.Contract is not { } contract) return;
            switch (document.Kind)
            {
                case SupervisionDocumentKind.Commencement:
                    if (await _documents.HasArchivedAsync(contract.Id, SupervisionDocumentKind.QuantityReport))
                        throw new InvalidOperationException("أُرشف محضر حصر كميات لهذا العقد — أعده إلى مسودة أولاً");
                    contract.CommencementDate = null;
                    contract.Status = SupervisionContractStatus.AwaitingCommencement;
                    contract.TimeAlertPercent = null;
                    break;
                case SupervisionDocumentKind.EndOfWorks:
                    contract.ActualEndDate = null;
                    contract.Status = SupervisionContractStatus.Running;
                    break;
                case SupervisionDocumentKind.QuantityReport:
                    var returned = (await _quantities.GetWithLinesAsync(document.Id))!;
                    (returned.MeasuredPercent, returned.ExecutedValue) = (null, null);
                    await MeasureAsync(contract, (await _quantities.GetArchivedAsync(contract.Id)).Where(r => r.DocumentId != document.Id).ToList(), now);
                    break;
                default:
                    return;
            }
            contract.UpdatedAt = now;
        }

        /// <summary>يعيد حساب محاضر العقد، ويعلّم بلوغ 80% من كمياته (ويمسحه إن نزل عنها)</summary>
        private async Task MeasureAsync(SupervisionContract contract, List<SupervisionQuantityReport> reports, DateTime now)
        {
            var items = await _contracts.GetItemsAsync(contract.Id);
            SupervisionQuantityRules.Recalculate(reports, items);
            contract.QuantityAlertAt = SupervisionQuantityRules.Consumed(reports, items) >= SupervisionQuantityRules.ConsumedAlertPercent
                ? contract.QuantityAlertAt ?? now
                : null;
        }

        // ════════════════════ الإشعارات ════════════════════

        /// <summary>بعد حفظ الأرشفة: المباشرة وانتهاء الأعمال لمتابع المشروع، وبلوغ الكميات 80% له أيضاً (مرة، ولو كان هو من أرشف)</summary>
        public async Task NotifyArchivedAsync(SupervisionDocument document, Viewer viewer, DateTime now)
        {
            if (document.Contract is not { } contract) return;
            var project = document.Project;
            var label = $"{project.Code} — {project.Name}: العقد {SupervisionContractSupport.Label(contract)}";
            if (SupervisionDocumentRules.IsMilestone(document.Kind))
            {
                var recipients = await _kit.FollowerOrHoldersAsync(project.FollowerUserId, project.BranchId, SupervisionPermissions.EditContract);
                var planned = SupervisionRules.PlannedEnd(contract.CommencementDate, contract.DurationDays);
                var (title, message) = document.Kind == SupervisionDocumentKind.Commencement
                    ? ("بدأت مدة عقد", $"{label} — المباشرة {contract.CommencementDate:yyyy/MM/dd} والإنجاز التعاقدي {planned:yyyy/MM/dd}")
                    : ("انتهت أعمال عقد", $"{label} — انتهت أعماله في {contract.ActualEndDate:yyyy/MM/dd} (الإنجاز التعاقدي {planned:yyyy/MM/dd})");
                await _kit.NotifyAsync(recipients.Where(id => id != viewer.Id), NotificationType.SupervisionContractMilestone, title, message,
                    SupervisionKit.ContractNotice, contract.Id, now);
            }
            if (document.Kind == SupervisionDocumentKind.QuantityReport && contract.QuantityAlertAt == now)
            {
                var recipients = await _kit.FollowerOrHoldersAsync(project.FollowerUserId, project.BranchId, SupervisionPermissions.ViewQuantities);
                await _kit.NotifyAsync(recipients, NotificationType.SupervisionQuantitiesConsumed, "بلغت كميات عقد 80%",
                    $"{label} — بلغ المنفَّذ 80% من كمياته أو أكثر: انظر في الحاجة إلى أمر زيادة أو الاستلام", SupervisionKit.ContractNotice, contract.Id, now);
            }
        }
    }
}
