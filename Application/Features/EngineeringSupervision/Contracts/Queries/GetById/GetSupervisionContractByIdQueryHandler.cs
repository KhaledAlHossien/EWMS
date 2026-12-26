using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Queries.GetById
{
    public class GetSupervisionContractByIdQueryHandler : IRequestHandler<GetSupervisionContractByIdQuery, SupervisionContractDto>
    {
        private readonly SupervisionContractSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionContractByIdQueryHandler(SupervisionContractSupport support, SupervisionKit kit)
        {
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionContractDto> Handle(GetSupervisionContractByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var contract = await _support.LoadAsync(request.Id, viewer);
            return await _support.DetailAsync(contract.Id, viewer);
        }
    }
}
