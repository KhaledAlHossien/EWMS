using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Documents.Queries.GetAll
{
    /// <summary>كل وثائق فرعه من الأنواع التي يرى (ملف المشروع أو العقد كاملاً)، الأحدث أولاً</summary>
    public class GetSupervisionDocumentsQueryHandler : IRequestHandler<GetSupervisionDocumentsQuery, PagedResultDto<SupervisionDocumentDto>>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionKit _kit;

        public GetSupervisionDocumentsQueryHandler(ISupervisionDocumentService service, SupervisionKit kit)
        {
            _service = service;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionDocumentDto>> Handle(GetSupervisionDocumentsQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var kinds = SupervisionDocumentRules.VisibleKinds(viewer);
            if (request.Filter.Kind is int kind && !kinds.Contains((SupervisionDocumentKind)kind))
                throw new UnauthorizedAccessException("لا تملك صلاحية عرض هذا النوع من الوثائق");
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (items, total) = await _service.SearchAsync(request.Filter, SupervisionRules.BranchLimit(viewer), kinds, viewer.Id, page, pageSize);
            foreach (var item in items) SupervisionDocumentSupport.Complete(item, viewer);
            return new PagedResultDto<SupervisionDocumentDto> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
