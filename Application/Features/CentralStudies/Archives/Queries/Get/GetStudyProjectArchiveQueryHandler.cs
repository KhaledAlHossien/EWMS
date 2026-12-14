using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Archives.Queries.Get
{
    /// <summary>يراها من يرى مخططات المشروع (ViewStudyDrawings) ومكتب الطباعة والأرشفة (ArchiveStudyProjectDrawings)، في فرع المشروع</summary>
    public class GetStudyProjectArchiveQueryHandler : IRequestHandler<GetStudyProjectArchiveQuery, StudyProjectArchiveDto>
    {
        private readonly StudyKit _kit;
        private readonly StudyArchiveSupport _support;

        public GetStudyProjectArchiveQueryHandler(StudyKit kit, StudyArchiveSupport support)
        {
            _kit = kit;
            _support = support;
        }

        public async Task<StudyProjectArchiveDto> Handle(GetStudyProjectArchiveQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var project = await _support.LoadForViewAsync(request.ProjectId, viewer);
            return await _support.DetailAsync(project, viewer);
        }
    }
}
