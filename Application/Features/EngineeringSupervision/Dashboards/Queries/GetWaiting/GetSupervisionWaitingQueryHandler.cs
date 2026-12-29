using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Dashboards.Queries.GetWaiting
{
    /// <summary>المعاملات المنتظرة، الأقدم أولاً</summary>
    public class GetSupervisionWaitingQueryHandler : IRequestHandler<GetSupervisionWaitingQuery, PagedResultDto<SupervisionWaitingDto>>
    {
        private readonly SupervisionWaitingSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionWaitingQueryHandler(SupervisionWaitingSupport support, SupervisionKit kit)
        {
            _support = support;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionWaitingDto>> Handle(GetSupervisionWaitingQuery request, CancellationToken ct)
        {
            var filter = request.Filter;
            var limit = SupervisionDashboardSupport.Limit(await _kit.ViewerAsync(), filter.BranchId);
            var (page, pageSize) = SupervisionRules.NormalizePaging(filter.Page, filter.PageSize);
            var now = DateTime.Now;

            var waiting = await _support.AllAsync(limit, filter.ProjectId, now);
            if (filter.Step is int step) waiting = waiting.Where(w => (int)w.Step == step).ToList();
            if (filter.LateOnly) waiting = await _support.LateAsync(waiting, now);
            return new PagedResultDto<SupervisionWaitingDto>
            {
                Items = await _support.CompleteAsync(waiting.Skip((page - 1) * pageSize).Take(pageSize).ToList(), now),
                TotalCount = waiting.Count,
                Page = page,
                PageSize = pageSize
            };
        }
    }
}
