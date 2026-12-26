using Application.Interfaces.CentralStudies;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.Delete
{
    public class DeleteStudyProjectCommandHandler : IRequestHandler<DeleteStudyProjectCommand, Unit>
    {
        private readonly IStudyProjectService _service;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _support;
        private readonly ISupervisionReferenceService _supervision;

        public DeleteStudyProjectCommandHandler(IStudyProjectService service, StudyKit kit, StudyProjectSupport support, ISupervisionReferenceService supervision)
        {
            _service = service;
            _kit = kit;
            _support = support;
            _supervision = supervision;
        }

        public async Task<Unit> Handle(DeleteStudyProjectCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var entity = await _support.LoadAsync(request.Id, viewer);
            if (entity.Status != StudyProjectStatus.Running)
                throw new InvalidOperationException("لا يُحذف إلا مشروع جارٍ لم يُعمل عليه — غيره يُلغى");
            if (await _service.HasContentAsync(entity.Id))
                throw new InvalidOperationException("للمشروع مهام أو مخططات أو مرفقات — ألغِه بدلاً من حذفه");
            // مشروع أُعيد فتحه بعد تسليمه وله مشروع إشراف يقرأ ملفه
            if (await _supervision.ExistsForStudyProjectAsync(entity.Id))
                throw new InvalidOperationException("فتح فرع الإشراف مشروعاً على هذه الدراسة — ألغِها بدلاً من حذفها");
            var requestId = entity.RequestId;
            var code = entity.Code;
            await _service.DeleteAsync(entity);   // المراحل والأقسام والتواقيع تُحذف معه
            await _kit.LogAsync(requestId, StudyEntityType.Project, request.Id, StudyLogAction.Deleted, $"حذف المشروع {code}");
            return Unit.Value;
        }
    }
}
