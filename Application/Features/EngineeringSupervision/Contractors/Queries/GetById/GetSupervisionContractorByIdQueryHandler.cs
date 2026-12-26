using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contractors.Queries.GetById
{
    public class GetSupervisionContractorByIdQueryHandler : IRequestHandler<GetSupervisionContractorByIdQuery, SupervisionContractorDto>
    {
        private readonly SupervisionContractorSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionContractorByIdQueryHandler(SupervisionContractorSupport support, SupervisionKit kit)
        {
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionContractorDto> Handle(GetSupervisionContractorByIdQuery request, CancellationToken ct) =>
            await _support.DetailAsync(request.Id, await _kit.ViewerAsync());
    }
}
