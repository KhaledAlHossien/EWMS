using Application.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contracts;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Guarantees.Commands.Create
{
    /// <summary>تأمين أو كفالة على عقد لم ينتهِ أمره ولو قبل توقيعه، أو تأمين أولي على عرض في عملية لم تنتهِ. تبدأ محجوزة</summary>
    public class CreateSupervisionGuaranteeCommandHandler : IRequestHandler<CreateSupervisionGuaranteeCommand, SupervisionGuaranteeDto>
    {
        private readonly ISupervisionGuaranteeService _service;
        private readonly SupervisionContractSupport _contracts;
        private readonly SupervisionTenderSupport _tenders;
        private readonly SupervisionGuaranteeSupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionGuaranteeCommandHandler(ISupervisionGuaranteeService service, SupervisionContractSupport contracts,
            SupervisionTenderSupport tenders, SupervisionGuaranteeSupport support, SupervisionKit kit)
        {
            _service = service;
            _contracts = contracts;
            _tenders = tenders;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionGuaranteeDto> Handle(CreateSupervisionGuaranteeCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var guarantee = new SupervisionGuarantee
            {
                Status = SupervisionGuaranteeStatus.Held,
                CreatedByUserId = viewer.Id,
                CreatedAt = DateTime.Now
            };
            var owner = request.Dto.BidId is int bidId ? await ForBidAsync(guarantee, bidId, viewer) : await ForContractAsync(guarantee, request.Dto.ContractId!.Value, viewer);
            SupervisionGuaranteeSupport.Apply(request.Dto, guarantee);
            SupervisionGuaranteeSupport.EnsureKind(guarantee);
            await _service.AddAsync(guarantee);

            var dto = await _support.DetailAsync(guarantee.Id, viewer);
            await _kit.LogAsync(SupervisionGuaranteeSupport.ProjectOf(guarantee), SupervisionEntityType.Guarantee, guarantee.Id, SupervisionLogAction.Created,
                $"أضاف {SupervisionGuaranteeSupport.Label(guarantee)}",
                $"{owner}\nالمبلغ: {SupervisionChanges.Number(dto.Amount)} {dto.CurrencyName}\nالانتهاء: {(dto.ExpiryDate is DateTime expiry ? $"{expiry:yyyy/MM/dd}" : "حتى تُعاد")}");
            return dto;
        }

        private async Task<string> ForContractAsync(SupervisionGuarantee guarantee, int contractId, Viewer viewer)
        {
            var contract = await _contracts.LoadOpenAsync(contractId, viewer);
            if (SupervisionRules.IsClosed(contract.Status))
                throw new InvalidOperationException($"العقد {SupervisionRules.Name(contract.Status)} — لا يُضاف إليه تأمين");
            (guarantee.ContractId, guarantee.Contract) = (contract.Id, contract);
            return $"العقد: {SupervisionContractSupport.Label(contract)}";
        }

        private async Task<string> ForBidAsync(SupervisionGuarantee guarantee, int bidId, Viewer viewer)
        {
            var bid = await _tenders.LoadBidAsync(bidId, viewer);
            SupervisionRules.EnsureOpen(bid.Tender.Project);
            if (SupervisionTenderRules.IsClosed(bid.Tender.Status))
                throw new InvalidOperationException($"عملية التعاقد {SupervisionRules.Name(bid.Tender.Status)} — لا يُضاف إلى عروضها تأمين");
            (guarantee.BidId, guarantee.Bid) = (bid.Id, bid);
            return $"عملية التعاقد: {SupervisionTenderRules.Label(bid.Tender)}";
        }
    }
}
