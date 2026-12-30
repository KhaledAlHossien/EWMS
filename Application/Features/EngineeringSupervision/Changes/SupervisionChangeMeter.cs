using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Changes
{
    /// <summary>
    /// يقيس أمر تغيير لم يُعتمد على عقده كما هو الآن: مسودات الأوامر وما ينتظر تواقيعه تتغير أرقامها باعتماد أمر آخر قبلها. وبعد
    /// الاعتماد تبقى أرقامه المحفوظة.
    /// </summary>
    public class SupervisionChangeMeter
    {
        private readonly ISupervisionChangeService _service;
        private readonly ISupervisionContractService _contracts;

        public SupervisionChangeMeter(ISupervisionChangeService service, ISupervisionContractService contracts)
        {
            _service = service;
            _contracts = contracts;
        }

        /// <summary>العقد نفسه المحمَّل مع الوثيقة، ومعه بنوده</summary>
        public async Task<SupervisionContract> MeasureAsync(SupervisionDocument document)
        {
            var contract = (await _contracts.GetByIdAsync(document.ContractId!.Value, withItems: true))!;
            if (document.Status != SupervisionDocumentStatus.Archived) SupervisionChangeRules.Measure(document.Change!, contract);
            return contract;
        }

        /// <summary>ما يمنع إرساله أو اعتماده الآن عدا مرحلة العقد (null = لا مانع)</summary>
        public async Task<string?> ProblemAsync(SupervisionDocument document)
        {
            if (document.Status == SupervisionDocumentStatus.Archived) return null;
            var (contract, change) = (await MeasureAsync(document), document.Change!);
            if (SupervisionChangeRules.FormProblem(change, contract) is string form) return form;
            if (SupervisionChangeRules.LimitProblem(change, contract) is string limit) return limit;
            if (SupervisionChangeRules.ChangesContract(change) && !await _service.HasJustificationAsync(document.Id)) return SupervisionChangeRules.NoJustification;
            return await _service.GetSettlementAsync(contract.Id, SupervisionChangeRules.ChangesValue(change)) is { } settled
                ? $"للعقد {SupervisionRules.Name(settled.Kind)} {settled.Number} حُسبت قبل هذا الأمر — أعد الوثيقة إلى مسودة أولاً" : null;
        }
    }
}
