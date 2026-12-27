using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Acceptances.Queries.GetAll
{
    public class GetSupervisionAcceptancesQueryHandler : IRequestHandler<GetSupervisionAcceptancesQuery, PagedResultDto<SupervisionAcceptanceDto>>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionAcceptanceSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionAcceptancesQueryHandler(ISupervisionDocumentService service, SupervisionAcceptanceSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionAcceptanceDto>> Handle(GetSupervisionAcceptancesQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (headers, total) = await _service.SearchAsync(request.Filter, SupervisionRules.BranchLimit(viewer),
                SupervisionAcceptanceRules.Kinds, viewer.Id, page, pageSize);
            return new PagedResultDto<SupervisionAcceptanceDto> { Items = await _support.ListAsync(headers, viewer), TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
