using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Guarantees.Queries.GetById
{
    public class GetSupervisionGuaranteeByIdQueryHandler : IRequestHandler<GetSupervisionGuaranteeByIdQuery, SupervisionGuaranteeDto>
    {
        private readonly SupervisionGuaranteeSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionGuaranteeByIdQueryHandler(SupervisionGuaranteeSupport support, SupervisionKit kit)
        {
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionGuaranteeDto> Handle(GetSupervisionGuaranteeByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var guarantee = await _support.LoadAsync(request.Id, viewer);
            return await _support.DetailAsync(guarantee.Id, viewer);
        }
    }
}
