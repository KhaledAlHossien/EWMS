using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Tenders;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.Sign
{
    /// <summary>تسجيل توقيع العقد الورقي برقمه وتاريخه: تُقفل بياناته وبنوده، وينتظر التصديق</summary>
    public class SignSupervisionContractCommandHandler : IRequestHandler<SignSupervisionContractCommand, SupervisionContractDto>
    {
        private readonly SupervisionContractSupport _support;
        private readonly SupervisionKit _kit;

        public SignSupervisionContractCommandHandler(SupervisionContractSupport support, SupervisionKit kit)
        {
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionContractDto> Handle(SignSupervisionContractCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var contract = await _support.LoadOpenAsync(request.Id, viewer, withItems: true);
            if (contract.Status != SupervisionContractStatus.Preparing)
                throw new InvalidOperationException($"العقد {SupervisionRules.Name(contract.Status)} — يُسجَّل التوقيع لعقد قيد الإعداد");
            var number = SupervisionRules.Clean(request.Dto.Number) ?? contract.Number ?? throw new InvalidOperationException("رقم العقد مطلوب عند تسجيل التوقيع");
            await _support.EnsureNumberFreeAsync(number, contract.Id);
            if (contract.Value <= 0) throw new InvalidOperationException("قيمة العقد صفر — أكملها قبل تسجيل التوقيع");
            if (SupervisionContractSupport.UnpricedProblem(contract.Items.Count(i => i.UnitPrice == 0)) is string unpriced)
                throw new InvalidOperationException(unpriced);
            SupervisionRules.EnsureEligible(contract.Contractor, DateTime.Today);

            contract.Number = number;
            contract.ContractDate = request.Dto.ContractDate.Date;
            contract.Status = SupervisionContractStatus.AwaitingCertification;
            SupervisionTenderRules.FollowContract(contract, DateTime.Now);
            return await _support.SaveActionAsync(contract, request.Dto.RowVersion, viewer, SupervisionLogAction.StatusChanged,
                $"سجّل توقيع العقد {SupervisionContractSupport.Label(contract)}", $"تاريخ التوقيع: {contract.ContractDate:yyyy/MM/dd}");
        }
    }
}
