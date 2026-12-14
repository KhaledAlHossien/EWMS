using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Assignments.Commands.Create
{
    public class CreateStudyAssignmentCommandHandler : IRequestHandler<CreateStudyAssignmentCommand, StudyAssignmentDto>
    {
        private readonly IStudyAssignmentService _service;
        private readonly IStudyRequestService _requests;
        private readonly IStudyNumberService _numbers;
        private readonly StudyKit _kit;
        private readonly StudyAssignmentSupport _support;

        public CreateStudyAssignmentCommandHandler(IStudyAssignmentService service, IStudyRequestService requests, IStudyNumberService numbers, StudyKit kit, StudyAssignmentSupport support)
        {
            _service = service;
            _requests = requests;
            _numbers = numbers;
            _kit = kit;
            _support = support;
        }

        public async Task<StudyAssignmentDto> Handle(CreateStudyAssignmentCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var studyRequest = await _requests.GetByIdAsync(request.Dto.RequestId) ?? throw new KeyNotFoundException("الطلب غير موجود");
            StudyRules.EnsureInScope(viewer, studyRequest.BranchId);
            await _kit.EnsureCanIssueCentralDocumentAsync(viewer, studyRequest, StudyRules.CentralAssignmentNotCoordination);
            StudyRules.EnsureApproved(studyRequest.Status, "الطلب");
            if (await _service.ExistsForRequestAsync(studyRequest.Id))
                throw new InvalidOperationException("للطلب تكليف داخلي مسبقاً — تكليف واحد لكل طلب");
            // مشروع فرع جغرافي قديم أُنشئ بالإحالة المباشرة (قبل 2026-11-29) بلا تكليف: لا سلسلة ثانية للطلب نفسه
            if (studyRequest.Project is { Status: not StudyProjectStatus.Cancelled })
                throw new InvalidOperationException("للدراسة مشروع قائم — لا يصدر لها تكليف");
            await _support.EnsureDepartmentAsync(request.Dto.FollowingDepartmentId, studyRequest.BranchId);
            await _support.EnsureRegionalFollowingAsync(studyRequest, request.Dto.FollowingDepartmentId);
            var projectCode = await _support.NewProjectCodeAsync(studyRequest, request.Dto.AssignmentDate, request.Dto.AdminArchiveNumber);

            var entity = new StudyAssignment
            {
                RequestId = studyRequest.Id,
                ProjectCode = projectCode,
                CreatedByUserId = viewer.Id,
                Status = StudyDocumentStatus.Draft,
                CreatedAt = DateTime.Now
            };
            StudyAssignmentSupport.Apply(request.Dto, entity);
            var year = DateTime.Today.Year;
            entity.AssignmentNumber = StudyRules.FormatNumber(StudyDocumentType.Assignment, year,
                await _numbers.NextAsync(StudyDocumentType.Assignment, year));

            await _service.AddAsync(entity);
            await _kit.LogAsync(entity.RequestId, StudyEntityType.Assignment, entity.Id, StudyLogAction.Created,
                $"أصدر التكليف الداخلي {entity.AssignmentNumber}");
            return await _support.DetailAsync(entity.Id, viewer);
        }
    }
}
