using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.PriceMatches.Queries.GetAll
{
    public class GetSupervisionPriceMatchesQueryHandler : IRequestHandler<GetSupervisionPriceMatchesQuery, PagedResultDto<SupervisionPriceMatchDto>>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionPriceMatchSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionPriceMatchesQueryHandler(ISupervisionDocumentService service, SupervisionPriceMatchSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionPriceMatchDto>> Handle(GetSupervisionPriceMatchesQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (headers, total) = await _service.SearchAsync(request.Filter, SupervisionRules.BranchLimit(viewer),
                [SupervisionDocumentKind.PriceMatch], viewer.Id, page, pageSize);
            return new PagedResultDto<SupervisionPriceMatchDto> { Items = await _support.ListAsync(headers, viewer), TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
