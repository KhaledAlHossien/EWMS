using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.FollowUp;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Projects.Queries.GetAll
{
    public class GetSupervisionProjectsQueryHandler : IRequestHandler<GetSupervisionProjectsQuery, PagedResultDto<SupervisionProjectDto>>
    {
        private readonly ISupervisionProjectService _service;
        private readonly SupervisionProjectSupport _support;
        private readonly SupervisionFollowUpSupport _followUp;
        private readonly SupervisionKit _kit;

        public GetSupervisionProjectsQueryHandler(ISupervisionProjectService service, SupervisionProjectSupport support, SupervisionFollowUpSupport followUp, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _followUp = followUp;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionProjectDto>> Handle(GetSupervisionProjectsQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (items, total) = await _service.SearchAsync(request.Filter, SupervisionRules.BranchLimit(viewer), viewer.Id, page, pageSize);
            var now = DateTime.Now;
            foreach (var item in items) await _support.CompleteAsync(item, viewer, now);
            await _followUp.AddAsync(items, viewer, now);
            return new PagedResultDto<SupervisionProjectDto> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
