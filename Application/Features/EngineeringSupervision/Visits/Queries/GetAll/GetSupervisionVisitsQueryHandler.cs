using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Visits.Queries.GetAll
{
    /// <summary>زيارات فرعه، الأحدث موعداً أولاً؛ ومن يُدخل نتائج زياراته وحدها لا يرى غيرها</summary>
    public class GetSupervisionVisitsQueryHandler : IRequestHandler<GetSupervisionVisitsQuery, PagedResultDto<SupervisionVisitDto>>
    {
        private readonly ISupervisionVisitService _visits;
        private readonly SupervisionVisitSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionVisitsQueryHandler(ISupervisionVisitService visits, SupervisionVisitSupport support, SupervisionKit kit)
        {
            _visits = visits;
            _support = support;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionVisitDto>> Handle(GetSupervisionVisitsQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            int? staffId = request.Filter.Mine || !viewer.Has(SupervisionPermissions.ViewVisits) ? viewer.Id : null;
            var (ids, total) = await _visits.SearchAsync(request.Filter, SupervisionRules.BranchLimit(viewer), staffId, DateTime.Now, page, pageSize);
            return new PagedResultDto<SupervisionVisitDto> { Items = await _support.ListAsync(ids, viewer), TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
