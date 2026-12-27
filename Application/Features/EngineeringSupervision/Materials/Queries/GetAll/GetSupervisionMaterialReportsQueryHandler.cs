using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Materials.Queries.GetAll
{
    public class GetSupervisionMaterialReportsQueryHandler : IRequestHandler<GetSupervisionMaterialReportsQuery, PagedResultDto<SupervisionMaterialReportDto>>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionMaterialSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionMaterialReportsQueryHandler(ISupervisionDocumentService service, SupervisionMaterialSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionMaterialReportDto>> Handle(GetSupervisionMaterialReportsQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (headers, total) = await _service.SearchAsync(request.Filter, SupervisionRules.BranchLimit(viewer),
                SupervisionDocumentRules.MaterialKinds, viewer.Id, page, pageSize);
            return new PagedResultDto<SupervisionMaterialReportDto>
            {
                Items = await _support.ListAsync(headers, viewer), TotalCount = total, Page = page, PageSize = pageSize
            };
        }
    }
}
