using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Changes;
using Application.Features.EngineeringSupervision.Quantities;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Documents
{
    /// <summary>
    /// أثر الوثيقة المؤرشفة على عقدها، والتراجع عنه حين تعود مسودة: أمر المباشرة يبدأ مدة العقد، وكتاب الانتهاء ينهيها، ومحضر
    /// الحصر يدخل في المتراكم، ومحضر الاستلام المقبول يبدأ الضمان أو ينهي العقد. الأثر يُحفظ مع الوثيقة في حفظ واحد. وأثر أمر
    /// التغيير في SupervisionChangeEffects، وأثر وثائق التعاقد على عمليتها في SupervisionTenderEffects.
    /// </summary>
    public class SupervisionDocumentEffects
    {
        private readonly ISupervisionDocumentService _documents;
        private readonly ISupervisionQuantityService _quantities;
        private readonly ISupervisionContractService _contracts;
        private readonly SupervisionChangeEffects _changes;
        private readonly SupervisionTenderEffects _tenders;

        public SupervisionDocumentEffects(ISupervisionDocumentService documents, ISupervisionQuantityService quantities, ISupervisionContractService contracts,
            SupervisionChangeEffects changes, SupervisionTenderEffects tenders)
        {
            _documents = documents;
            _quantities = quantities;
            _contracts = contracts;
            _changes = changes;
            _tenders = tenders;
        }

        public async Task ApplyAsync(SupervisionDocument document, DateTime now)
        {
            if (document.TenderId != null) await _tenders.ApplyAsync(document, now);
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
                case SupervisionDocumentKind.QuantityReport or SupervisionDocumentKind.QuantitySurvey:
                    var reports = await _quantities.GetArchivedAsync(contract.Id);
                    reports.Add((await _quantities.GetWithLinesAsync(document.Id))!);
                    Measure(contract, reports, await _contracts.GetItemsAsync(contract.Id), now);
                    break;
                case SupervisionDocumentKind.ChangeOrder:
                    await _changes.ApplyAsync(document, now);
                    await RemeasureAsync(document.Change!, contract, now);
                    break;
                // محضر «مرفوض» يُؤرشف بلا أثر ولا تاريخ مؤثر، ويُعاد الكشف بمحضر جديد
                case SupervisionDocumentKind.ProvisionalAcceptance or SupervisionDocumentKind.FinalAcceptance
                    when document.Acceptance!.Result != SupervisionAcceptanceResult.Rejected:
                    var acceptance = document.Acceptance;
                    document.EffectiveDate = acceptance.InspectionDate;
                    if (document.Kind == SupervisionDocumentKind.FinalAcceptance)
                    {
                        contract.Status = SupervisionContractStatus.FinallyAccepted;
                        break;
                    }
                    contract.Status = SupervisionContractStatus.ProvisionallyAccepted;
                    (contract.WarrantyStart, contract.WarrantyEnd) = (acceptance.WarrantyStart, acceptance.WarrantyEnd);
                    contract.WarrantyAlertAt = null;
                    break;
                default:
                    return;
            }
            // رمز تزامن العقد: وثيقتان تغيّران أثره في اللحظة نفسها لا تمران معاً
            contract.UpdatedAt = now;
        }

        public async Task UndoAsync(SupervisionDocument document, DateTime now)
        {
            if (document.TenderId != null) await _tenders.UndoAsync(document, now);
            if (document.Contract is not { } contract) return;
            switch (document.Kind)
            {
                case SupervisionDocumentKind.Commencement:
                    if (await _documents.HasArchivedAsync(contract.Id, SupervisionDocumentRules.QuantityKinds))
                        throw new InvalidOperationException("أُرشف محضر حصر كميات لهذا العقد — أعده إلى مسودة أولاً");
                    contract.CommencementDate = null;
                    contract.Status = SupervisionContractStatus.AwaitingCommencement;
                    contract.TimeAlertPercent = null;
                    break;
                case SupervisionDocumentKind.EndOfWorks:
                    contract.ActualEndDate = null;
                    contract.Status = SupervisionContractStatus.Running;
                    break;
                case SupervisionDocumentKind.QuantityReport or SupervisionDocumentKind.QuantitySurvey:
                    var returned = (await _quantities.GetWithLinesAsync(document.Id))!;
                    (returned.MeasuredPercent, returned.ExecutedValue) = (null, null);
                    Measure(contract, (await _quantities.GetArchivedAsync(contract.Id)).Where(r => r.DocumentId != document.Id).ToList(),
                        await _contracts.GetItemsAsync(contract.Id), now);
                    break;
                case SupervisionDocumentKind.ChangeOrder:
                    await _changes.UndoAsync(document, now);
                    await RemeasureAsync(document.Change!, contract, now);
                    break;
                case SupervisionDocumentKind.ProvisionalAcceptance when document.EffectiveDate != null:
                    document.EffectiveDate = null;
                    contract.Status = SupervisionContractStatus.WorksEnded;
                    (contract.WarrantyStart, contract.WarrantyEnd, contract.WarrantyAlertAt) = (null, null, null);
                    break;
                case SupervisionDocumentKind.FinalAcceptance when document.EffectiveDate != null:
                    document.EffectiveDate = null;
                    contract.Status = SupervisionContractStatus.ProvisionallyAccepted;
                    break;
                // لا أثر لقرار اللجنة على العقد، لكن محضرها يقوم عليه (SupervisionDocumentRules.BuildsOnOthers)
                case SupervisionDocumentKind.ProvisionalCommittee or SupervisionDocumentKind.FinalCommittee:
                    break;
                default:
                    return;
            }
            contract.UpdatedAt = now;
        }

        /// <summary>تغيّرت كميات العقد في هذا الحفظ نفسه: نسبة إنجازه تُحسب من الكميات بعد التغيير</summary>
        private async Task RemeasureAsync(SupervisionContractChange change, SupervisionContract contract, DateTime now)
        {
            if (change.Lines.Count == 0) return;
            Measure(contract, await _quantities.GetArchivedAsync(contract.Id), contract.Items.Select(i => new SupervisionContractItemDto
            {
                Id = i.Id,
                Quantity = i.Quantity,
                QuantityChange = i.QuantityChange,
                UnitPrice = i.UnitPrice
            }).ToList(), now);
        }

        /// <summary>يعيد حساب محاضر العقد، ويعلّم بلوغ 80% من كمياته (ويمسحه إن نزل عنها)</summary>
        private static void Measure(SupervisionContract contract, List<SupervisionQuantityReport> reports, IReadOnlyCollection<SupervisionContractItemDto> items, DateTime now)
        {
            SupervisionQuantityRules.Recalculate(reports, items);
            contract.QuantityAlertAt = SupervisionQuantityRules.Consumed(reports, items) >= SupervisionQuantityRules.ConsumedAlertPercent
                ? contract.QuantityAlertAt ?? now
                : null;
        }
    }
}
