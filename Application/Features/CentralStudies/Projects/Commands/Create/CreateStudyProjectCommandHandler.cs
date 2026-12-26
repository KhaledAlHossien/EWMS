using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.Create
{
    /// <summary>
    /// الإنشاء اليدوي: يبقى لأمر بدء معتمد لم يُنشأ مشروعه تلقائياً (أمر اعتُمد قبل 2026-12-20، أو تعذّر الإنشاء عند الاعتماد —
    /// مثلاً تكليف بلا كود مشروع). الإنشاء نفسه في StudyProjectCreator.
    /// </summary>
    public class CreateStudyProjectCommandHandler : IRequestHandler<CreateStudyProjectCommand, StudyProjectDto>
    {
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _support;
        private readonly StudyProjectCreator _creator;

        public CreateStudyProjectCommandHandler(StudyKit kit, StudyProjectSupport support, StudyProjectCreator creator)
        {
            _kit = kit;
            _support = support;
            _creator = creator;
        }

        public async Task<StudyProjectDto> Handle(CreateStudyProjectCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var order = await _creator.LoadOrderAsync(request.Dto.StartOrderId);
            var studyRequest = order.Response.Assignment.Request;
            StudyRules.EnsureInScope(viewer, studyRequest.BranchId);
            await _creator.EnsureCreatableAsync(order);
            // دراسة الفرع الجغرافي: ينشئ مشروعها التنسيق والارتباط؛ ومشروع المركزية لا ينشئه موظفو التنسيق
            StudyRules.EnsureRegionalFollower(viewer, order.Response.Assignment);
            await _kit.EnsureCanIssueCentralDocumentAsync(viewer, studyRequest, StudyRules.CentralProjectNotCoordination);

            var project = await _creator.CreateAsync(order, viewer, new StudyProjectCreator.Spec(request.Dto.Code, request.Dto.Name,
                request.Dto.PlannedStartDate, request.Dto.PlannedEndDate, request.Dto.ActualStartDate), automatic: false);
            return await _support.DetailAsync(project.Id, viewer);
        }
    }
}
