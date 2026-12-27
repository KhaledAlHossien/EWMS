using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.QualityReports.Queries.GetAll
{
    public class GetSupervisionQualityReportsQueryHandler : IRequestHandler<GetSupervisionQualityReportsQuery, PagedResultDto<SupervisionQualityReportDto>>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionQualityReportSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionQualityReportsQueryHandler(ISupervisionDocumentService service, SupervisionQualityReportSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionQualityReportDto>> Handle(GetSupervisionQualityReportsQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (headers, total) = await _service.SearchAsync(request.Filter, SupervisionRules.BranchLimit(viewer),
                [SupervisionDocumentKind.QualityReport], viewer.Id, page, pageSize);
            return new PagedResultDto<SupervisionQualityReportDto>
            {
                Items = await _support.ListAsync(headers, viewer), TotalCount = total, Page = page, PageSize = pageSize
            };
        }
    }
}
