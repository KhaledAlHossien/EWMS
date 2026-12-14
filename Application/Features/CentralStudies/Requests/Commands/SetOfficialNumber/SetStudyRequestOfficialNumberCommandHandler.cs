using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Requests.Commands.SetOfficialNumber
{
    /// <summary>
    /// وصل الكتاب الرسمي لطلب شفهي (قرار المستخدم 2026-11-29): الرقم الرسمي يحل محل XXX في الطلب، وفي كود المشروع
    /// المولّد به (التكليف والمشروع، المركزية أو الفرع الجغرافي) — يُستبدل مقطع رقم الطلب وحده. الكود المكتوب يدوياً يبقى.
    /// بصلاحية EditStudyRequest في فرع الطلب، في أي مرحلة ما لم يُلغَ الطلب.
    /// </summary>
    public class SetStudyRequestOfficialNumberCommandHandler : IRequestHandler<SetStudyRequestOfficialNumberCommand, StudyRequestDto>
    {
        private readonly IStudyRequestService _service;
        private readonly StudyKit _kit;
        private readonly StudyRequestSupport _support;

        public SetStudyRequestOfficialNumberCommandHandler(IStudyRequestService service, StudyKit kit, StudyRequestSupport support)
        {
            _service = service;
            _kit = kit;
            _support = support;
        }

        public async Task<StudyRequestDto> Handle(SetStudyRequestOfficialNumberCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var entity = await _support.LoadAsync(request.Id, viewer);
            if (!entity.IsVerbal)
                throw new InvalidOperationException($"الطلب ليس شفهياً — رقمه الرسمي {entity.RequestNumber} مسجّل");
            if (entity.Status == StudyDocumentStatus.Cancelled)
                throw new InvalidOperationException("الطلب ملغى — لا يُسجَّل له رقم رسمي");

            var number = request.Dto.RequestNumber.Trim();
            if (await _service.NumberExistsAsync(number, entity.Id))
                throw new InvalidOperationException(string.Format(StudyRequestSupport.DuplicateNumber, number));

            // الأكواد تُحسب برقم XXX الحالي قبل تغييره
            var assignment = entity.Assignment;
            var project = entity.Project;
            var assignmentCode = assignment == null ? null : StudyRules.CodeWithRequestNumber(entity, assignment.ProjectCode, number);
            var projectCode = project == null ? null : StudyRules.CodeWithRequestNumber(entity, project.Code, number);
            foreach (var code in new[] { assignmentCode, projectCode }.OfType<string>().Distinct())
                if (await _service.ProjectCodeUsedElsewhereAsync(code, entity.Id))
                    throw new InvalidOperationException($"كود المشروع بعد الرقم الرسمي «{code}» مستخدم في دراسة أخرى — تحقق من الرقم");

            var now = DateTime.Now;
            var changes = new List<string>();
            if (assignment != null && assignmentCode != null)
            {
                changes.Add($"كود التكليف {assignment.AssignmentNumber}: {assignment.ProjectCode} ← {assignmentCode}");
                assignment.ProjectCode = assignmentCode;
                assignment.UpdatedAt = now;
            }
            if (project != null && projectCode != null)
            {
                changes.Add($"كود المشروع: {project.Code} ← {projectCode}");
                project.Code = projectCode;
                project.UpdatedAt = now;
            }
            entity.RequestNumber = number;
            entity.IsVerbal = false;
            entity.UpdatedAt = now;
            await _service.UpdateAsync(entity, request.Dto.RowVersion);   // الطلب والتكليف والمشروع في حفظ واحد

            await _kit.LogAsync(entity.Id, StudyEntityType.Request, entity.Id, StudyLogAction.Edited,
                $"سجّل الرقم الرسمي {number} للطلب الشفهي", changes.Count == 0 ? null : string.Join("\n", changes));
            return await _support.DetailAsync(entity.Id, viewer);
        }
    }
}
