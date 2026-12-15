using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies.Projects;
using Application.Interfaces.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Schedules.Commands.Submit
{
    /// <summary>
    /// يؤكده من يرفع المخطط بعد اعتماد ضبط الجودة وفي المشروع ملف PDF. يُحفظ من أكّده ومتى (ويُمسح الاعتماد السابق)، وتُنشأ سطور
    /// تواقيعه بحسب المسار (2026-12-10، StudyRules.RequiredSigners) ويُشعَر أول موقّع، ومن يدير مراحل العمل ومدير المشروع.
    /// مكتب الطباعة والأرشفة يُشعَر بعد اكتمال التواقيع. بعد رفض التسليم أو رفض أحد الموقّعين يُؤكَّد المخطط من جديد.
    /// </summary>
    public class SubmitStudyScheduleCommandHandler : IRequestHandler<SubmitStudyScheduleCommand, StudyProjectDto>
    {
        private readonly IStudyProjectService _service;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _projects;
        private readonly StudyScheduleSupport _support;

        public SubmitStudyScheduleCommandHandler(IStudyProjectService service, StudyKit kit, StudyProjectSupport projects, StudyScheduleSupport support)
        {
            _service = service;
            _kit = kit;
            _projects = projects;
            _support = support;
        }

        public async Task<StudyProjectDto> Handle(SubmitStudyScheduleCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            StudyRules.Require(viewer, StudyPermissions.UploadSchedule, "يؤكد الجدول الزمني لتنفيذ المشروع التخطيط وإدارة المشاريع");
            var project = await _projects.LoadAsync(request.ProjectId, viewer);
            if (project.Status != StudyProjectStatus.Running)
                throw new InvalidOperationException("يُؤكَّد الجدول الزمني لتنفيذ مشروع جارٍ فقط");
            if (project.QualityPhase == StudyQualityPhase.ScheduleUploaded)
                throw new InvalidOperationException(project.ScheduleApprovedAt == null
                    ? "أُكّد الجدول الزمني لتنفيذ المشروع مسبقاً — بانتظار تواقيعه"
                    : "اعتُمد الجدول الزمني لتنفيذ المشروع بكامل تواقيعه — الخطوة التالية الطباعة والأرشفة");
            if (project.QualityPhase == StudyQualityPhase.Archived)
                throw new InvalidOperationException("طُبعت مخططات المشروع وأُرشفت — تسليم المشروع قيد التوقيع");
            if (project.QualityPhase != StudyQualityPhase.QualityApproved)
                throw new InvalidOperationException("يُرفع الجدول الزمني لتنفيذ المشروع بعد اعتماد ضبط الجودة المشروع");
            var files = await _service.GetScheduleFilesAsync(project.Id);
            // الـ PDF وحده إلزامي؛ ملف XML اختياري للعرض التفاعلي
            if (files.All(f => f.Kind != (int)StudyScheduleFileKind.Pdf))
                throw new InvalidOperationException("ارفع ملف PDF للجدول الزمني لتنفيذ المشروع قبل التأكيد (ملف XML اختياري)");

            var now = DateTime.Now;
            project.QualityPhase = StudyQualityPhase.ScheduleUploaded;
            project.ScheduleSubmittedByUserId = viewer.Id;
            project.ScheduleSubmittedAt = now;
            project.ScheduleApprovedByUserId = null;
            project.ScheduleApprovedAt = null;
            project.ScheduleSignatureId = null;
            project.UpdatedAt = now;
            await _support.ResetApprovalsAsync(project);   // يحفظها الحفظ التالي (السياق نفسه)
            await _service.UpdateAsync(project);

            await _kit.LogAsync(project.RequestId, StudyEntityType.Project, project.Id, StudyLogAction.Submitted,
                $"أكّد رفع الجدول الزمني لتنفيذ المشروع {project.Code}",
                string.Join("، ", files.Select(f => $"{f.KindName}: {f.FileName}")));
            await _kit.NotifyNextSignersAsync(ApprovalOwner.OfSchedule(project));
            await _projects.NotifyPlanManagersAsync(project, "رُفع الجدول الزمني لتنفيذ المشروع",
                $"رُفع الجدول الزمني لتنفيذ المشروع {project.Code} — {project.Name}: الخطوة التالية تواقيع اعتماده، ثم الطباعة والأرشفة وتسليم المشروع");
            await _kit.NotifyProjectFollowersAsync(project, "رُفع الجدول الزمني لتنفيذ المشروع", "بدأت تواقيع اعتماده");
            return await _projects.DetailAsync(project.Id, viewer);
        }
    }
}
