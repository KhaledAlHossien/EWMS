using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies.Archives;
using Application.Features.CentralStudies.Schedules;
using Application.Features.EngineeringSupervision;
using Application.Interfaces.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.ConfirmHandover
{
    /// <summary>
    /// تسليم المشروع بتأكيد واحد (قرار المستخدم 2026-12-10، بدل تواقيع إدارة المشاريع ورئيس الفرع والتنسيق — وقّعوا الجدول الزمني للتنفيذ
    /// الزمني قبلُ): من يملك ConfirmStudyProjectHandover (الديوان أو التنسيق والارتباط) في فرع المشروع، مركزياً كان أو جغرافياً، بعد
    /// الطباعة والأرشفة. يكتمل المشروع (تاريخ الانتهاء الفعلي) ويُحفظ من أكّده ومتى، ويُشعَر من يدير مراحله ومدير المشروع. لا رفض هنا.
    /// ومنه يبدأ عمل فرع الإشراف: تظهر الدراسة في «جاهز للتنفيذ» ويُشعَر من يفتح مشاريعه (2026-12-26).
    /// </summary>
    public class ConfirmStudyProjectHandoverCommandHandler : IRequestHandler<ConfirmStudyProjectHandoverCommand, StudyProjectDto>
    {
        private readonly IStudyProjectService _service;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _projects;
        private readonly StudyScheduleSupport _schedule;
        private readonly SupervisionStudyNotices _supervision;

        public ConfirmStudyProjectHandoverCommandHandler(IStudyProjectService service, StudyKit kit, StudyProjectSupport projects,
            StudyScheduleSupport schedule, SupervisionStudyNotices supervision)
        {
            _supervision = supervision;
            _service = service;
            _kit = kit;
            _projects = projects;
            _schedule = schedule;
        }

        public async Task<StudyProjectDto> Handle(ConfirmStudyProjectHandoverCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            StudyRules.Require(viewer, StudyPermissions.ConfirmHandover, "يؤكد تسليم المشروع الديوان أو التنسيق والارتباط");
            var project = await _projects.LoadAsync(request.ProjectId, viewer);
            StudyArchiveRules.EnsureHandoverAllowed(project);
            // سطور تسليم قديمة لم تُقرَّر (قبل 2026-12-10) تحذفها الهجرة؛ إن بقي شيء فلا تأكيد فوقه
            if (await _schedule.HandoverPendingAsync(project.Id))
                throw new InvalidOperationException("تسليم هذا المشروع قيد التوقيع بالطريقة السابقة");

            var now = DateTime.Now;
            project.Status = StudyProjectStatus.Completed;
            project.ActualEndDate ??= now.Date;
            project.HandedOverByUserId = viewer.Id;
            project.HandedOverAt = now;
            project.UpdatedAt = now;
            await _service.UpdateAsync(project);

            await _kit.LogAsync(project.RequestId, StudyEntityType.Project, project.Id, StudyLogAction.Approved,
                $"أكّد تسليم المشروع {project.Code} — اكتمل المشروع");
            await _projects.NotifyPlanManagersAsync(project, "سُلِّم مشروع دراسات",
                $"أُكّد تسليم المشروع {project.Code} — {project.Name}: اكتمل المشروع");
            await _kit.NotifyBranchHeadsAsync(project, "سُلِّم مشروع دراسات", $"أكّد {viewer.User.FullName} التسليم — اكتمل المشروع");
            await _kit.NotifyProjectFollowersAsync(project, "سُلِّم مشروع دراسات", $"أكّد {viewer.User.FullName} التسليم — اكتمل المشروع");
            await _supervision.DeliveredAsync(project);
            return await _projects.DetailAsync(project.Id, viewer);
        }
    }
}
