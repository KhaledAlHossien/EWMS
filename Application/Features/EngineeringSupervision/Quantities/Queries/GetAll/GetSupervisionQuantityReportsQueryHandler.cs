using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Quantities.Queries.GetAll
{
    public class GetSupervisionQuantityReportsQueryHandler : IRequestHandler<GetSupervisionQuantityReportsQuery, PagedResultDto<SupervisionQuantityReportDto>>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionQuantitySupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionQuantityReportsQueryHandler(ISupervisionDocumentService service, SupervisionQuantitySupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionQuantityReportDto>> Handle(GetSupervisionQuantityReportsQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (headers, total) = await _service.SearchAsync(request.Filter, SupervisionRules.BranchLimit(viewer),
                SupervisionDocumentRules.QuantityKinds, viewer.Id, page, pageSize);
            return new PagedResultDto<SupervisionQuantityReportDto>
            {
                Items = await _support.ListAsync(headers, viewer), TotalCount = total, Page = page, PageSize = pageSize
            };
        }
    }
}
