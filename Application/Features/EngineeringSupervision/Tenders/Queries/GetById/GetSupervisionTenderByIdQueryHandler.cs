using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Queries.GetById
{
    public class GetSupervisionTenderByIdQueryHandler : IRequestHandler<GetSupervisionTenderByIdQuery, SupervisionTenderDto>
    {
        private readonly SupervisionTenderSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionTenderByIdQueryHandler(SupervisionTenderSupport support, SupervisionKit kit)
        {
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionTenderDto> Handle(GetSupervisionTenderByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var dto = await _support.DetailAsync(request.Id, viewer);
            SupervisionRules.EnsureInScope(viewer, dto.BranchId);
            return dto;
        }
    }
}
