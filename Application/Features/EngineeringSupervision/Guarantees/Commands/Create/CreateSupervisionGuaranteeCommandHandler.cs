using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contracts;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Guarantees.Commands.Create
{
    /// <summary>تأمين أو كفالة على عقد لم ينتهِ أمره، ولو قبل توقيعه. تبدأ محجوزة</summary>
    public class CreateSupervisionGuaranteeCommandHandler : IRequestHandler<CreateSupervisionGuaranteeCommand, SupervisionGuaranteeDto>
    {
        private readonly ISupervisionGuaranteeService _service;
        private readonly SupervisionContractSupport _contracts;
        private readonly SupervisionGuaranteeSupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionGuaranteeCommandHandler(ISupervisionGuaranteeService service, SupervisionContractSupport contracts,
            SupervisionGuaranteeSupport support, SupervisionKit kit)
        {
            _service = service;
            _contracts = contracts;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionGuaranteeDto> Handle(CreateSupervisionGuaranteeCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var contract = await _contracts.LoadOpenAsync(request.Dto.ContractId, viewer);
            if (SupervisionRules.IsClosed(contract.Status))
                throw new InvalidOperationException($"العقد {SupervisionRules.Name(contract.Status)} — لا يُضاف إليه تأمين");

            var guarantee = new SupervisionGuarantee
            {
                ContractId = contract.Id,
                Status = SupervisionGuaranteeStatus.Held,
                CreatedByUserId = viewer.Id,
                CreatedAt = DateTime.Now
            };
            SupervisionGuaranteeSupport.Apply(request.Dto, guarantee);
            await _service.AddAsync(guarantee);

            var dto = await _support.DetailAsync(guarantee.Id, viewer);
            await _kit.LogAsync(contract.Project, SupervisionEntityType.Guarantee, guarantee.Id, SupervisionLogAction.Created,
                $"أضاف {SupervisionRules.GuaranteeLabel(guarantee.Kind, guarantee.Form, guarantee.Number, contract.Contractor.Name)}",
                $"العقد: {SupervisionContractSupport.Label(contract)}\nالمبلغ: {SupervisionChanges.Number(dto.Amount)} {dto.CurrencyName}\nالانتهاء: {(dto.ExpiryDate is DateTime expiry ? $"{expiry:yyyy/MM/dd}" : "حتى تُعاد")}");
            return dto;
        }
    }
}
