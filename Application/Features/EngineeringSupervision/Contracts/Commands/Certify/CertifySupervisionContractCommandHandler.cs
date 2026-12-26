using Application.DTOs.Response.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.Certify
{
    public class CertifySupervisionContractCommandHandler : IRequestHandler<CertifySupervisionContractCommand, SupervisionContractDto>
    {
        private readonly SupervisionContractSupport _support;
        private readonly SupervisionKit _kit;

        public CertifySupervisionContractCommandHandler(SupervisionContractSupport support, SupervisionKit kit)
        {
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionContractDto> Handle(CertifySupervisionContractCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var contract = await _support.LoadOpenAsync(request.Id, viewer);
            if (contract.Status != SupervisionContractStatus.AwaitingCertification)
                throw new InvalidOperationException($"العقد {SupervisionRules.Name(contract.Status)} — يُسجَّل التصديق لعقد موقّع بانتظاره");
            var date = request.Dto.CertifiedDate.Date;
            if (date < contract.ContractDate)
                throw new InvalidOperationException($"تاريخ التصديق لا يسبق تاريخ توقيع العقد ({contract.ContractDate:yyyy/MM/dd})");

            contract.CertifiedDate = date;
            contract.Status = SupervisionContractStatus.AwaitingCommencement;
            return await _support.SaveActionAsync(contract, request.Dto.RowVersion, viewer, SupervisionLogAction.StatusChanged,
                $"سجّل تصديق العقد {SupervisionContractSupport.Label(contract)}", $"تاريخ التصديق: {date:yyyy/MM/dd}");
        }
    }
}
