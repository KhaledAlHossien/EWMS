using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Indicators.Queries.Get
{
    public class GetSupervisionIndicatorsQueryHandler : IRequestHandler<GetSupervisionIndicatorsQuery, SupervisionIndicatorsDto>
    {
        private readonly SupervisionIndicatorSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionIndicatorsQueryHandler(SupervisionIndicatorSupport support, SupervisionKit kit)
        {
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionIndicatorsDto> Handle(GetSupervisionIndicatorsQuery request, CancellationToken ct) =>
            await _support.BuildAsync(request.Filter, await _kit.ViewerAsync());
    }
}
