using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.TenderSessions.Queries.GetAll
{
    public class GetSupervisionTenderSessionsQueryHandler : IRequestHandler<GetSupervisionTenderSessionsQuery, PagedResultDto<SupervisionTenderSessionDto>>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionTenderSessionSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionTenderSessionsQueryHandler(ISupervisionDocumentService service, SupervisionTenderSessionSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionTenderSessionDto>> Handle(GetSupervisionTenderSessionsQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (headers, total) = await _service.SearchAsync(request.Filter, SupervisionRules.BranchLimit(viewer), SupervisionTenderDocumentRules.Sessions, viewer.Id, page, pageSize);
            return new PagedResultDto<SupervisionTenderSessionDto> { Items = await _support.ListAsync(headers, viewer), TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
