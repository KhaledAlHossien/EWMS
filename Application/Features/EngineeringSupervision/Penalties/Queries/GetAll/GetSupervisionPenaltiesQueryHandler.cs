using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Penalties.Queries.GetAll
{
    public class GetSupervisionPenaltiesQueryHandler : IRequestHandler<GetSupervisionPenaltiesQuery, PagedResultDto<SupervisionPenaltyDto>>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionPenaltySupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionPenaltiesQueryHandler(ISupervisionDocumentService service, SupervisionPenaltySupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionPenaltyDto>> Handle(GetSupervisionPenaltiesQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (headers, total) = await _service.SearchAsync(request.Filter, SupervisionRules.BranchLimit(viewer),
                [SupervisionDocumentKind.PenaltyLetter], viewer.Id, page, pageSize);
            return new PagedResultDto<SupervisionPenaltyDto> { Items = await _support.ListAsync(headers, viewer), TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
