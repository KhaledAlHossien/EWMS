using Application.DTOs.Response.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.Terminate
{
    /// <summary>فسخ عقد موقّع لم ينتهِ أمره. نهائي، وكفالاته يُقرَّر أمرها بعده (مصادرة أو إفراج)</summary>
    public class TerminateSupervisionContractCommandHandler : IRequestHandler<TerminateSupervisionContractCommand, SupervisionContractDto>
    {
        private readonly SupervisionContractSupport _support;
        private readonly SupervisionKit _kit;

        public TerminateSupervisionContractCommandHandler(SupervisionContractSupport support, SupervisionKit kit)
        {
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionContractDto> Handle(TerminateSupervisionContractCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var contract = await _support.LoadOpenAsync(request.Id, viewer);
            if (!SupervisionRules.CanTerminate(contract.Status))
                throw new InvalidOperationException($"العقد {SupervisionRules.Name(contract.Status)} — يُفسخ عقد موقّع لم ينتهِ أمره");

            contract.Status = SupervisionContractStatus.Terminated;
            contract.ClosingReason = request.Dto.Reason.Trim();
            return await _support.SaveActionAsync(contract, request.Dto.RowVersion, viewer, SupervisionLogAction.Closed,
                $"فسخ العقد {SupervisionContractSupport.Label(contract)}", $"السبب: {contract.ClosingReason}");
        }
    }
}
