using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Projects;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.ActivityLogs.Queries.GetByProject
{
    /// <summary>كل ما حدث في المشروع وعقوده وكفالاته وجداول كمياته ومرفقاته، الأحدث أولاً</summary>
    public class GetSupervisionProjectLogQueryHandler : IRequestHandler<GetSupervisionProjectLogQuery, PagedResultDto<SupervisionActivityLogDto>>
    {
        private readonly ISupervisionActivityLogService _service;
        private readonly SupervisionProjectSupport _projects;
        private readonly SupervisionKit _kit;

        public GetSupervisionProjectLogQueryHandler(ISupervisionActivityLogService service, SupervisionProjectSupport projects, SupervisionKit kit)
        {
            _service = service;
            _projects = projects;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionActivityLogDto>> Handle(GetSupervisionProjectLogQuery request, CancellationToken ct)
        {
            var project = await _projects.LoadAsync(request.ProjectId, await _kit.ViewerAsync());
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Page, request.PageSize);
            var (items, total) = await _service.GetForProjectAsync(project.Id, page, pageSize);
            return new PagedResultDto<SupervisionActivityLogDto> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
