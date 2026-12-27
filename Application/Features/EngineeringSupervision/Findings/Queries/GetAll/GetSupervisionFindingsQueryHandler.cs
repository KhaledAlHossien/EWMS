using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Findings.Queries.GetAll
{
    /// <summary>ملاحظات فرعه: المفتوحة أولاً بترتيب موعد معالجتها</summary>
    public class GetSupervisionFindingsQueryHandler : IRequestHandler<GetSupervisionFindingsQuery, PagedResultDto<SupervisionFindingDto>>
    {
        private readonly ISupervisionFindingService _service;
        private readonly SupervisionKit _kit;

        public GetSupervisionFindingsQueryHandler(ISupervisionFindingService service, SupervisionKit kit)
        {
            _service = service;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionFindingDto>> Handle(GetSupervisionFindingsQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var today = DateTime.Today;
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (items, total) = await _service.SearchAsync(request.Filter, SupervisionRules.BranchLimit(viewer), today, page, pageSize);
            foreach (var item in items) SupervisionFindingRules.Complete(item, today);
            return new PagedResultDto<SupervisionFindingDto> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
