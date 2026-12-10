using Application.DTOs.Response;
using Application.Features.CentralStudies.Projects;
using Application.Interfaces;
using Domain.Entities.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Schedules.Commands.Submit
{
    /// <summary>
    /// يؤكده من يرفع المخطط بعد اعتماد ضبط الجودة وفي المشروع ملف PDF. يُحفظ من أكّده ومتى (وتُمسح موافقة إدارة التصميم السابقة)،
    /// وتُشعَر إدارة التصميم (SignStudyAsDesignManagement في فرع المشروع) لتوافق عليه أو تعيده (2026-12-10)، ومن يدير مراحل العمل ومدير المشروع.
    /// مكتب الطباعة والأرشفة يُشعَر بعد موافقة إدارة التصميم. بعد رفض التسليم أو إعادة إدارة التصميم يُؤكَّد المخطط من جديد.
    /// </summary>
    public class SubmitStudyScheduleCommandHandler : IRequestHandler<SubmitStudyScheduleCommand, StudyProjectDto>
    {
        private readonly IStudyProjectService _service;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _projects;

        public SubmitStudyScheduleCommandHandler(IStudyProjectService service, StudyKit kit, StudyProjectSupport projects)
        {
            _service = service;
            _kit = kit;
            _projects = projects;
        }

        public async Task<StudyProjectDto> Handle(SubmitStudyScheduleCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            StudyRules.Require(viewer, StudyPermissions.UploadSchedule, "يؤكد مخطط التنفيذ الزمني التخطيط وإدارة المشاريع");
            var project = await _projects.LoadAsync(request.ProjectId, viewer);
            if (project.Status != StudyProjectStatus.Running)
                throw new InvalidOperationException("يُؤكَّد مخطط التنفيذ الزمني لمشروع جارٍ فقط");
            if (project.QualityPhase == StudyQualityPhase.ScheduleUploaded)
                throw new InvalidOperationException(project.ScheduleApprovedAt == null
                    ? "أُكّد مخطط التنفيذ الزمني مسبقاً — بانتظار موافقة إدارة التصميم"
                    : "وافقت إدارة التصميم على مخطط التنفيذ الزمني — الخطوة التالية الطباعة والأرشفة");
            if (project.QualityPhase == StudyQualityPhase.Archived)
                throw new InvalidOperationException("طُبعت مخططات المشروع وأُرشفت — تسليم المشروع قيد التوقيع");
            if (project.QualityPhase != StudyQualityPhase.QualityApproved)
                throw new InvalidOperationException("يُرفع مخطط التنفيذ الزمني بعد اعتماد ضبط الجودة المشروع");
            var files = await _service.GetScheduleFilesAsync(project.Id);
            // الـ PDF وحده إلزامي؛ ملف XML اختياري للعرض التفاعلي
            if (files.All(f => f.Kind != (int)StudyScheduleFileKind.Pdf))
                throw new InvalidOperationException("ارفع ملف PDF لمخطط التنفيذ الزمني قبل التأكيد (ملف XML اختياري)");

            var now = DateTime.Now;
            project.QualityPhase = StudyQualityPhase.ScheduleUploaded;
            project.ScheduleSubmittedByUserId = viewer.Id;
            project.ScheduleSubmittedAt = now;
            project.ScheduleApprovedByUserId = null;
            project.ScheduleApprovedAt = null;
            project.ScheduleSignatureId = null;
            project.UpdatedAt = now;
            await _service.UpdateAsync(project);

            await _kit.LogAsync(project.RequestId, StudyEntityType.Project, project.Id, StudyLogAction.Submitted,
                $"أكّد رفع مخطط التنفيذ الزمني للمشروع {project.Code}",
                string.Join("، ", files.Select(f => $"{f.KindName}: {f.FileName}")));
            await _kit.NotifyHoldersAsync(StudyPermissions.SignAsDesignManagement, project.BranchId, null, "مخطط تنفيذ زمني بانتظار موافقتك",
                $"رُفع مخطط التنفيذ الزمني للمشروع {project.Code} — {project.Name}: راجعه ثم وافق عليه أو أعده إلى التخطيط بسبب",
                StudyEntityType.Project, project.Id);
            await _projects.NotifyPlanManagersAsync(project, "رُفع مخطط التنفيذ الزمني",
                $"رُفع مخطط التنفيذ الزمني للمشروع {project.Code} — {project.Name}: الخطوة التالية موافقة إدارة التصميم، ثم الطباعة والأرشفة وتسليم المشروع");
            return await _projects.DetailAsync(project.Id, viewer);
        }
    }
}
