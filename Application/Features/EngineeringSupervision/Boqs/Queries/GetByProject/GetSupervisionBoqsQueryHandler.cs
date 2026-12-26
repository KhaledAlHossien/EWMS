using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Projects;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Boqs.Queries.GetByProject
{
    /// <summary>نسخ جدول الكميات بلا بنودها، الأحدث أولاً</summary>
    public class GetSupervisionBoqsQueryHandler : IRequestHandler<GetSupervisionBoqsQuery, List<SupervisionBoqDto>>
    {
        private readonly ISupervisionBoqService _service;
        private readonly SupervisionProjectSupport _projects;
        private readonly SupervisionKit _kit;

        public GetSupervisionBoqsQueryHandler(ISupervisionBoqService service, SupervisionProjectSupport projects, SupervisionKit kit)
        {
            _service = service;
            _projects = projects;
            _kit = kit;
        }

        public async Task<List<SupervisionBoqDto>> Handle(GetSupervisionBoqsQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var project = await _projects.LoadAsync(request.ProjectId, viewer);
            var boqs = await _service.GetForProjectAsync(project.Id);
            foreach (var boq in boqs) SupervisionBoqSupport.Complete(boq, project, viewer);
            return boqs;
        }
    }
}
