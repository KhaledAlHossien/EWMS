using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.TenderAwards.Queries.GetAll
{
    public class GetSupervisionTenderAwardsQueryHandler : IRequestHandler<GetSupervisionTenderAwardsQuery, PagedResultDto<SupervisionTenderAwardDto>>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionTenderAwardSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionTenderAwardsQueryHandler(ISupervisionDocumentService service, SupervisionTenderAwardSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionTenderAwardDto>> Handle(GetSupervisionTenderAwardsQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (headers, total) = await _service.SearchAsync(request.Filter, SupervisionRules.BranchLimit(viewer), SupervisionTenderDocumentRules.Awards, viewer.Id, page, pageSize);
            return new PagedResultDto<SupervisionTenderAwardDto> { Items = await _support.ListAsync(headers, viewer), TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
