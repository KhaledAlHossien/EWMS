using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Tenders;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.Cancel
{
    /// <summary>إلغاء عقد لم يُباشَر. نهائي: كمياته لا تُحسب متعاقداً عليها، وكفالاته يُقرَّر أمرها بعده</summary>
    public class CancelSupervisionContractCommandHandler : IRequestHandler<CancelSupervisionContractCommand, SupervisionContractDto>
    {
        private readonly SupervisionContractSupport _support;
        private readonly SupervisionKit _kit;

        public CancelSupervisionContractCommandHandler(SupervisionContractSupport support, SupervisionKit kit)
        {
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionContractDto> Handle(CancelSupervisionContractCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var contract = await _support.LoadOpenAsync(request.Id, viewer);
            if (!SupervisionRules.CanCancel(contract.Status))
                throw new InvalidOperationException($"العقد {SupervisionRules.Name(contract.Status)} — لا يُلغى{(SupervisionRules.CanTerminate(contract.Status) ? "، ويُفسخ عند اللزوم" : string.Empty)}");

            contract.Status = SupervisionContractStatus.Cancelled;
            contract.ClosingReason = request.Dto.Reason.Trim();
            SupervisionTenderRules.FollowContract(contract, DateTime.Now);
            return await _support.SaveActionAsync(contract, request.Dto.RowVersion, viewer, SupervisionLogAction.Cancelled,
                $"ألغى العقد {SupervisionContractSupport.Label(contract)}", $"السبب: {contract.ClosingReason}");
        }
    }
}
